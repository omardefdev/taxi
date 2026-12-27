using System.Net;
using System.Text;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;
using Taxi.IntegrationTests.Events;
using Taxi.IntegrationTests.Identity;
using Taxi.IntegrationTests.Support;
using Taxi.Modules.Admin.Application;
using Taxi.Persistence;
using Taxi.Persistence.Requests;
using Taxi.Shared.Api;
using Taxi.Shared.Errors;
using Taxi.Shared.Requests;

namespace Taxi.IntegrationTests.Requests;

/// <summary>PLAN-16 section 3.6 by itself: a request with a key, on a path that lives in the tests alone (AC-16-f).</summary>
public sealed class RepeatedRequestTests(IdentityServer server) : IClassFixture<IdentityServer>, IAsyncLifetime
{
    private const string Path = "/catalog/wishes";

    private TaxiHost _host = null!;
    private AppUser _rider = null!;

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        await server.QueryAsync<int>("DROP SCHEMA IF EXISTS wishes CASCADE; SELECT 1");
        _host = server.Start(Configure);
        await using (var scope = _host.Services.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<WishContext>().GetService<IRelationalDatabaseCreator>().CreateTablesAsync(Cancellation);
        }

        _rider = await RiderAsync();
    }

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public async Task A_request_without_a_key_is_refused(string? key)
    {
        Assert.Equal("400 common.idempotency_key_required", AppUser.Short(await SendAsync(_rider, key, """{"text":"a"}""")));
        Assert.Equal(0, await CountAsync("wishes"));
    }

    [Theory]
    [InlineData("1")]
    [InlineData("not a key at all")]
    [InlineData("00000000-0000-0000-0000-000000000000")]
    [InlineData("{0192f000-0000-7000-8000-000000000001}")]
    public async Task A_text_that_is_no_key_is_refused_by_its_header(string key)
    {
        var answer = await SendAsync(_rider, key, """{"text":"a"}""");

        Assert.Equal("400 common.validation_failed", AppUser.Short(answer));
        Assert.Equal(["Idempotency-Key: malformed"], answer.FieldErrors());
    }

    [Theory]
    [InlineData("""{"text":"أمنية","number":7}""")]
    [InlineData("""{ "number": 7, "text": "\u0623\u0645\u0646\u064a\u0629" }""")]
    public async Task The_same_request_gets_the_first_answer_again_and_changes_nothing(string repeated)
    {
        var key = NewKey();

        var first = await SendAsync(_rider, key, """{"text":"أمنية","number":7}""");
        var second = await SendAsync(_rider, key, repeated);
        // The address is the same one for the server, so the key is too.
        var third = await SendAsync(_rider, key.ToUpperInvariant(), repeated, "/Catalog/Wishes/");

        Assert.Equal(HttpStatusCode.Created, first.Status);
        Assert.Contains("أمنية", first.Text, StringComparison.Ordinal);
        Assert.Equal((first.Status, first.Text, "application/json; charset=utf-8"), (second.Status, second.Text, $"{second.MediaType}"));
        Assert.Equal((first.Status, first.Text), (third.Status, third.Text));
        Assert.Equal((1, 1), (await CountAsync("wishes"), await CountAsync("kept_answers")));
    }

    [Theory]
    [InlineData("""{"text":"b"}""")]
    [InlineData("""{"text":"a","number":1}""")]
    [InlineData("""{"text":"A"}""")]
    // The key is asked before anybody reads what the body means.
    [InlineData("{}")]
    [InlineData("no JSON")]
    [InlineData("")]
    public async Task The_same_key_with_another_body_is_refused(string other)
    {
        var key = NewKey();
        Assert.Equal(HttpStatusCode.Created, (await SendAsync(_rider, key, """{"text":"a"}""")).Status);

        Assert.Equal("422 common.idempotency_key_reused", AppUser.Short(await SendAsync(_rider, key, other)));
        Assert.Equal(1, await CountAsync("wishes"));
    }

    [Fact]
    public async Task A_key_belongs_to_one_account_and_one_path()
    {
        var (key, other) = (NewKey(), await RiderAsync());

        var answers = new[]
        {
            await SendAsync(_rider, key, """{"text":"a"}"""),
            await SendAsync(other, key, """{"text":"b"}"""),
            await SendAsync(_rider, key, """{"text":"c"}""", Path + "/of-another-path"),
        };

        Assert.Equal(["a", "b", "c"], answers.Select(answer => answer.Member("text")));
        Assert.Equal(3, await CountAsync("wishes"));
    }

    [Fact]
    public async Task Two_requests_at_one_moment_make_one_change_and_get_one_answer()
    {
        for (var round = 0; round < 20; round++)
        {
            var key = NewKey();

            var answers = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => SendAsync(_rider, key, """{"text":"a"}""")));

            Assert.Single(answers.Select(answer => (answer.Status, answer.Text)).Distinct());
            Assert.Equal(HttpStatusCode.Created, answers[0].Status);
        }

        Assert.Equal(20, await CountAsync("wishes"));
    }

    [Fact]
    public async Task A_refusal_is_not_kept_and_leaves_nothing()
    {
        var key = NewKey();

        Assert.Equal("409 common.version_conflict", AppUser.Short(await SendAsync(_rider, key, """{"text":"refuse"}""")));
        Assert.Equal("409 common.version_conflict", AppUser.Short(await SendAsync(_rider, key, """{"text":"refuse"}""")));
        Assert.Equal((0, 0), (await CountAsync("wishes"), await CountAsync("kept_answers")));
        // The key is still new, also for another body.
        Assert.Equal(HttpStatusCode.Created, (await SendAsync(_rider, key, """{"text":"a"}""")).Status);
    }

    [Fact]
    public async Task An_answer_goes_after_the_hours_of_the_setting_and_its_key_is_new_again()
    {
        var key = NewKey();
        var first = await SendAsync(_rider, key, """{"text":"a"}""");

        server.Clock.Advance(TimeSpan.FromHours(24) - TimeSpan.FromSeconds(1));
        await RemoveAsync();
        // The access token lived for minutes.
        await _rider.RefreshAsync();
        Assert.Equal(first.Text, (await SendAsync(_rider, key, """{"text":"a"}""")).Text);

        server.Clock.Advance(TimeSpan.FromSeconds(1));
        await RemoveAsync();
        Assert.Equal(0, await CountAsync("kept_answers"));
        Assert.NotEqual(first.Text, (await SendAsync(_rider, key, """{"text":"a"}""")).Text);
        Assert.Equal(2, await CountAsync("wishes"));
    }

    [Fact]
    public async Task The_setting_gives_the_hours()
    {
        await SendAsync(_rider, NewKey(), """{"text":"a"}""");
        await ChangeHoursAsync("1", 0);
        server.Clock.Advance(TimeSpan.FromHours(1));

        await RemoveAsync();

        Assert.Equal(0, await CountAsync("kept_answers"));
        await server.QueryAsync<int>("DELETE FROM admin.settings RETURNING 1");
    }

    [Fact]
    public async Task A_server_removes_the_old_answers_by_itself()
    {
        await SendAsync(_rider, NewKey(), """{"text":"a"}""");
        server.Clock.Advance(TimeSpan.FromHours(25));

        await using var other = server.Start(builder =>
        {
            Configure(builder);
            builder.ConfigureServices(services => services.Configure<KeptAnswerRemovalOptions>(
                removal => removal.Interval = TimeSpan.FromMilliseconds(20)));
        });
        _ = other.Services;

        await EventHost.WaitUntilAsync(async () => await CountAsync("kept_answers") == 0);
    }

    [Fact]
    public async Task A_body_that_is_too_large_and_a_caller_without_a_session_are_refused()
    {
        Assert.Equal(
            "413 common.payload_too_large",
            AppUser.Short(await SendAsync(_rider, NewKey(), $$"""{"text":"{{new string('a', 17_000)}}"}""")));
        var stranger = server.Rider();
        stranger.Host = _host;
        Assert.Equal("401 identity.session_expired", AppUser.Short(await SendAsync(stranger, null, "{}")));
    }

    private static string NewKey() => Guid.NewGuid().ToString();

    private async Task<AppUser> RiderAsync()
    {
        var rider = server.Rider();
        rider.Host = _host;
        return await rider.EnterAsync();
    }

    private static Task<Answer> SendAsync(AppUser rider, string? key, string body, string path = Path) =>
        rider.PostTextAsync(path, body, key is null ? [] : [(IdempotencyRules.HeaderName, key)]);

    private async Task<int> CountAsync(string table) => (int)Assert.Single(await server.QueryAsync<long>($"SELECT count(*) FROM wishes.{table}"));

    private async Task RemoveAsync()
    {
        await using var scope = _host.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<KeptAnswerRemoval>().RunAsync(Cancellation);
    }

    private async Task ChangeHoursAsync(string hours, long version)
    {
        await using var scope = _host.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<SettingService>().ChangeAsync(
            new("cfg.security.idempotency_ttl_h", "global", hours, version), Cancellation);
    }

    private static void Configure(IWebHostBuilder builder)
    {
        builder.ConfigureServices(services => services.AddModuleDbContext<WishContext>(WishContext.Module));
        ProbeModule.AddTo(builder, endpoints =>
        {
            var wishes = endpoints.MapApi().MapGroup(Path).ForRiders().RequireIdempotencyKey(WishContext.Module);
            wishes.MapPost("", MakeAsync);
            wishes.MapPost("/of-another-path", MakeAsync);
        });
    }

    private static Task<KeptAnswer> MakeAsync(
        WishBody body, IRequestContext request, IKeptAnswers answers, WishContext context, CancellationToken cancellationToken) =>
        answers.OnceAsync(
            request.RequireRepeatable(),
            async () =>
            {
                var wish = new Wish { Id = Guid.NewGuid(), Text = body.Text };
                context.Wishes.Add(wish);
                await context.SaveChangesAsync(cancellationToken);
                // After the save, so that the refusal has to take it back.
                return body.Text == "refuse"
                    ? throw new AppException(CommonErrors.VersionConflict)
                    : KeptAnswer.Of(StatusCodes.Status201Created, wish);
            },
            cancellationToken);

    private sealed record WishBody(string Text, int? Number);

    private sealed class Wish
    {
        public required Guid Id { get; init; }

        public required string Text { get; init; }
    }

    private sealed class WishContext(DbContextOptions<WishContext> options) : ModuleDbContext(options, Module)
    {
        public const string Module = "Wishes";

        public DbSet<Wish> Wishes => Set<Wish>();

        protected override void ConfigureModel(ModelBuilder modelBuilder) => modelBuilder.MapKeptAnswers();
    }
}
