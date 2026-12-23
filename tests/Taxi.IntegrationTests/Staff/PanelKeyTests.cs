using System.Security.Cryptography;
using System.Xml.Linq;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Taxi.IntegrationTests.Support;
using Taxi.Modules.Identity.Infrastructure;

namespace Taxi.IntegrationTests.Staff;

/// <summary>
/// The keys of the panel, and the change of a key of the configuration with the steps of
/// docs/dev/README.md section 6. Every test has a database of its own, because it changes the keys.
/// </summary>
public sealed class PanelKeyTests(PostgresServer postgres)
{
    private const string Value = "what the keys protect";

    [Fact]
    public async Task The_keys_survive_a_restart_and_every_server_has_them()
    {
        var connection = await PrepareAsync();
        string kept;
        await using (var first = Start(connection, TaxiHost.PanelKey))
        {
            kept = Protect(first);
            await using var second = Start(connection, TaxiHost.PanelKey);
            Assert.Equal(Value, Open(second, kept));
        }

        await using var restarted = Start(connection, TaxiHost.PanelKey);
        Assert.Equal(Value, Open(restarted, kept));
    }

    [Fact]
    public async Task The_rows_of_the_database_are_not_enough_to_read_them()
    {
        var connection = await PrepareAsync();
        await using var host = Start(connection, TaxiHost.PanelKey);
        var kept = Protect(host);

        var row = XElement.Parse(Assert.Single(await RowsAsync(connection)));
        var secret = Assert.Single(row.Descendants(), element => element.Name.LocalName == "encryptedSecret");
        Assert.Equal([PanelKeyCipher.Element], secret.Elements().Select(element => element.Name.LocalName));
        Assert.DoesNotContain(row.Descendants(), element => element.Name.LocalName == "masterKey");

        // A server with the database and another key opens nothing, and does not begin a new key ring in silence.
        await using var thief = Start(connection, TaxiHost.NewKey());
        Assert.ThrowsAny<Exception>(() => Open(thief, kept));
        Assert.ThrowsAny<Exception>(() => Protect(thief));
        Assert.Single(await RowsAsync(connection));
    }

    [Fact]
    public async Task A_change_of_the_key_of_the_configuration_loses_nothing()
    {
        var connection = await PrepareAsync();
        var (oldKey, newKey) = (TaxiHost.NewKey(), TaxiHost.NewKey());
        string kept;
        await using (var before = Start(connection, oldKey))
        {
            kept = Protect(before);
        }

        var rows = await RowsAsync(connection);
        // Step 1: every server also accepts the new key.
        await using var waiting = Start(connection, oldKey, newKey);
        Assert.Equal(Value, Open(waiting, kept));
        // Step 2: the first server writes with the new key, while another one is still at step 1. Then that one follows.
        await using var changed = Start(connection, newKey, oldKey);
        Assert.Equal(Value, Open(changed, kept));
        Assert.NotEqual(rows, await RowsAsync(connection));
        await using var late = Start(connection, oldKey, newKey);
        Assert.Equal(Value, Open(late, kept));
        await using var followed = Start(connection, newKey, oldKey);
        Assert.Equal(Value, Open(followed, kept));

        // Step 3: the old key is gone.
        await using var after = Start(connection, newKey);
        Assert.Equal(Value, Open(after, kept));
        Assert.Single(await RowsAsync(connection));
    }

    [Fact]
    public async Task A_change_of_the_signing_key_does_not_touch_the_panel()
    {
        var connection = await PrepareAsync();
        await using var before = Start(connection, TaxiHost.PanelKey);
        var kept = Protect(before);

        await using var after = new TaxiHost(connection, builder => builder.UseSetting("Identity:SigningKeys:Current", TaxiHost.NewKey()));

        Assert.Equal(Value, Open(after, kept));
    }

    [Fact]
    public void The_name_in_every_row_is_the_one_of_the_class_that_opens_it()
    {
        Assert.StartsWith(
            "Taxi.Modules.Identity.Infrastructure.PanelKeyDecryptor, Taxi.Modules.Identity, Version=1.0.0.0,",
            typeof(PanelKeyDecryptor).AssemblyQualifiedName!,
            StringComparison.Ordinal);
    }

    [Fact]
    public void A_changed_entry_does_not_open()
    {
        var cipher = new PanelKeyCipher([RandomNumberGenerator.GetBytes(32)]);
        var secret = cipher.Seal(new("masterKey", Value));
        Assert.Equal(Value, cipher.Open(secret).Value);

        var bytes = Convert.FromBase64String(secret.Value);
        bytes[^20] ^= 1;

        Assert.Throws<InvalidOperationException>(() => cipher.Open(new(PanelKeyCipher.Element, Convert.ToBase64String(bytes))));
    }

    private static TaxiHost Start(string connection, string current, string? previous = null) => new(connection, builder =>
    {
        builder.UseSetting("Identity:PanelKeys:Current", current);
        builder.UseSetting("Identity:PanelKeys:Previous", previous);
    });

    private static string Protect(TaxiHost host) => Protector(host).Protect(Value);

    private static string Open(TaxiHost host, string kept) => Protector(host).Unprotect(kept);

    private static IDataProtector Protector(TaxiHost host) =>
        host.Services.GetRequiredService<IDataProtectionProvider>().CreateProtector("test");

    private static Task<List<string>> RowsAsync(string connection) =>
        TestDatabase.QueryAsync<string>(connection, "SELECT xml FROM identity.panel_keys ORDER BY created_at");

    private async Task<string> PrepareAsync()
    {
        var connection = await postgres.CreateDatabaseAsync();
        await using var host = Start(connection, TaxiHost.PanelKey);
        await host.MigrateAsync();
        return connection;
    }
}
