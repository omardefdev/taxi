using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Taxi.IntegrationTests.Events;
using Taxi.IntegrationTests.Panel;
using Taxi.IntegrationTests.Realtime;
using Taxi.IntegrationTests.Staff;
using Taxi.IntegrationTests.Support;
using Taxi.Shared.Requests;

namespace Taxi.IntegrationTests.Deployment;

/// <summary>AC-13-d: who the client is, behind the proxy of an environment and behind somebody else.</summary>
public sealed class ProxyTests(StaffServer server) : IClassFixture<StaffServer>
{
    private const string Client = "203.0.113.7";
    private const string Proxy = "10.77.0.2";
    private const string Neighbour = "10.77.0.3";

    /// <summary>The name of the server inside the environment.</summary>
    private const string Inside = "server:8080";

    private const string Probe = "/health/probe";

    private static readonly (string, string)[] OfTheProxy =
        [("X-Forwarded-For", Client), ("X-Forwarded-Proto", "https"), ("X-Forwarded-Host", "localhost")];

    [Theory]
    // From the proxy of the setting.
    [InlineData("Testing", Proxy, Client, "203.0.113.7 https localhost")]
    [InlineData("Staging", Proxy, Client, "203.0.113.7 https localhost")]
    [InlineData("Production", Proxy, Client, "203.0.113.7 https localhost")]
    [InlineData("Staging", Proxy, "2001:db8::7", "2001:db8::7 https localhost")]
    [InlineData("Staging", "::ffff:10.77.0.2", Client, "203.0.113.7 https localhost")]
    // One hop: what a client wrote before the proxy added its line does not count.
    [InlineData("Staging", Proxy, "198.51.100.1, 203.0.113.7", "203.0.113.7 https localhost")]
    // From somebody else.
    [InlineData("Testing", Neighbour, Client, "10.77.0.3 http server:8080")]
    [InlineData("Staging", Neighbour, Client, "10.77.0.3 http server:8080")]
    [InlineData("Production", Neighbour, Client, "10.77.0.3 http server:8080")]
    // Development believes nobody, whatever its settings say.
    [InlineData("Development", Proxy, Client, "10.77.0.2 http server:8080")]
    public async Task The_server_believes_its_own_proxy_alone(string environment, string sender, string forwardedFor, string seen)
    {
        await using var host = Start(sender, builder =>
        {
            builder.UseEnvironment(environment);
            SilentSmsProvider.AddTo(builder);
        });
        using var client = host.CreateClient();

        var answer = await client.AskAsync(
            Probe, ("X-Forwarded-For", forwardedFor), ("X-Forwarded-Proto", "https"), ("X-Forwarded-Host", "localhost"));

        Assert.Equal(seen, answer.Text);
    }

    [Fact]
    public async Task The_switch_of_the_framework_that_believes_everybody_changes_nothing()
    {
        await using var host = Start(Neighbour, builder => builder.UseSetting("FORWARDEDHEADERS_ENABLED", "true"));
        using var client = host.CreateClient();

        Assert.Equal("10.77.0.3 http server:8080", (await client.AskAsync(Probe, OfTheProxy)).Text);
    }

    [Theory]
    [InlineData("localhost", 200)]
    [InlineData("LOCALHOST", 200)]
    [InlineData("elsewhere.example", 421)]
    [InlineData("localhost.elsewhere.example", 421)]
    [InlineData("localhost:8443", 421)]
    [InlineData(Inside, 421)]
    public async Task Another_name_than_the_public_one_is_refused(string name, int status)
    {
        await using var host = Start(Proxy);
        using var client = host.CreateClient();
        (string, string)[] headers = [("X-Forwarded-For", Client), ("X-Forwarded-Proto", "https"), ("X-Forwarded-Host", name)];

        Assert.Equal(status, (int)(await client.AskAsync("/admin/sign-in", headers)).Status);
        // Without the word of the proxy only the name inside is left.
        Assert.Equal(421, (int)(await client.AskAsync("/admin/sign-in")).Status);
        // What the environment asks of itself has no public name.
        Assert.Equal(200, (int)(await client.AskAsync("/health", headers)).Status);
        Assert.Equal(200, (int)(await client.AskAsync("/health")).Status);
        Assert.Equal(421, (int)(await client.AskAsync("/healthy")).Status);
    }

    [Fact]
    public async Task An_entry_of_the_audit_log_has_the_address_of_the_person_and_the_hub_accepts_the_public_address()
    {
        await using var host = Start(Proxy, forwards: true);
        var person = await server.JoinAsync("Auditor");
        using var browser = new Browser(host);

        // The cookies of the panel have their strict form, and work behind the proxy.
        await browser.OpenAsync("/admin");
        await browser.SendAsync(null, ("userName", person.UserName), ("password", person.Password));
        var home = await browser.SendAsync(null, ("code", person.App.Code()));
        Assert.Equal((200, "/admin"), (home.Status, home.Address));

        await EventHost.WaitUntilAsync(async () => (await AddressesAsync(person)).Count > 0);
        Assert.Equal([Client], await AddressesAsync(person));

        await using (var channel = await ChannelClient.OfAsync(host, browser))
        {
            Assert.True(channel.IsOpen);
        }

        foreach (var origin in (string[])["https://elsewhere.example", "http://localhost", "http://" + Inside])
        {
            var refusal = await Assert.ThrowsAsync<InvalidOperationException>(() => ChannelClient.OfAsync(host, browser, origin));
            Assert.EndsWith("status code: 403", refusal.Message, StringComparison.Ordinal);
        }
    }

    private Task<List<string>> AddressesAsync(Person person) => server.QueryAsync<string>(
        $"SELECT DISTINCT network_address FROM support.audit_entries WHERE actor_id = '{person.Id}' AND network_address IS NOT NULL");

    /// <summary>A host that hears a sender, as the network of an environment would bring it.</summary>
    /// <param name="sender">The address of the connection.</param>
    /// <param name="configure">What the test adds.</param>
    /// <param name="forwards">Whether that sender does the work of the proxy: it names the client, the scheme and the host.</param>
    private TaxiHost Start(string sender, Action<IWebHostBuilder>? configure = null, bool forwards = false) => server.Start(builder =>
    {
        builder.UseSetting("Public:Proxy", Proxy);
        builder.ConfigureServices(services => services.AddSingleton<IStartupFilter>(new Connection(IPAddress.Parse(sender), forwards)));
        ProbeModule.AddTo(builder, endpoints => endpoints.MapGet(Probe, (HttpContext context, IRequestContext request) =>
            $"{request.NetworkAddress} {context.Request.Scheme} {context.Request.Host}"));
        configure?.Invoke(builder);
    });

    private sealed class Connection(IPAddress sender, bool forwards) : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            app.Use((context, rest) =>
            {
                if (forwards)
                {
                    context.Request.Headers["X-Forwarded-For"] = Client;
                    context.Request.Headers["X-Forwarded-Proto"] = context.Request.Scheme;
                    context.Request.Headers["X-Forwarded-Host"] = context.Request.Host.Value;
                }

                context.Connection.RemoteIpAddress = sender;
                context.Request.Scheme = "http";
                context.Request.Host = new(Inside);
                return rest(context);
            });
            next(app);
        };
    }
}
