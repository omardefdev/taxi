using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Taxi.IntegrationTests.Support;

namespace Taxi.IntegrationTests.Identity;

/// <summary>
/// AC-05-l: after everything that a person does with a session, the code, the tokens and the keys are
/// in no log line, no event and no table, and the phone number is only where it belongs.
/// </summary>
public sealed partial class LeakTests(IdentityServer server) : IClassFixture<IdentityServer>
{
    private const string Name = "Zenobia Haddad";

    [Theory]
    [InlineData("rider")]
    [InlineData("driver")]
    public async Task After_a_full_sign_in_the_secrets_are_nowhere(string app)
    {
        var log = new CapturedLog();
        await using var host = server.Start(log.AddTo);
        var user = app == "rider" ? server.Rider() : new AppUser(server, "driver", IdentityServer.NewPhone(), "ar");
        if (app == "driver")
        {
            await server.AddDriverAsync(user.Phone, Name);
        }

        user.Host = host;
        var secrets = new Dictionary<string, string>(StringComparer.Ordinal);

        var code = await user.NewCodeAsync();
        await user.VerifyAsync(code[..^1] + (code[^1] == '0' ? '1' : '0'));
        Assert.Equal("200", AppUser.Short(await user.VerifyAsync(code)));
        Keep("first");
        if (app == "rider")
        {
            await user.PostAsync("/rider/registration", new { name = Name });
            await user.AcceptAsync("Terms");
            await user.AcceptAsync("PrivacyPolicy");
        }

        Assert.Equal(Name, (await user.AskAsync($"/{app}/profile")).Member("name"));
        await user.RefreshAsync();
        Keep("second");
        // A lost answer, a stranger with the token, and a token that is none.
        await user.RefreshAsync(secrets["first refresh token"]);
        await user.RefreshAsync(user.RefreshToken, Guid.NewGuid());
        await user.RefreshAsync(user.AccessToken);
        await user.AskAsync($"/{app}/caller", user.RefreshToken);
        Assert.Equal("204", AppUser.Short(await user.SignOutAsync()));

        // The log
        Assert.Contains(log.Lines, line => line.Contains("/auth/otp/verify", StringComparison.Ordinal));
        Assert.Contains(log.Lines, line => line.Contains("INSERT INTO identity.sessions", StringComparison.Ordinal));
        Assert.Empty(Found(log.Lines, [.. Forms(secrets), new("phone", user.Phone), new("local phone", user.Phone[4..]), new("name", Name)]));

        Assert.DoesNotContain(log.Lines, line => HasCode(line, code));

        // Every table of the module, the events among them
        var tables = await server.QueryAsync<string>("SELECT table_name::text FROM information_schema.tables WHERE table_schema = 'identity'");
        Assert.All(["sessions", "devices", "verification_codes", "outbox_events"], table => Assert.Contains(table, tables));
        var places = new List<string>();
        foreach (var table in tables)
        {
            var rows = await server.QueryAsync<string>($"SELECT row_to_json(row)::text FROM identity.{table} row");
            Assert.Empty(Found(rows, Forms(secrets)));
            Assert.DoesNotContain(rows, row => HasCode(row, code));
            places.AddRange(rows.Where(row => row.Contains(user.Phone[4..], StringComparison.Ordinal)).Select(_ => table).Distinct());
        }

        Assert.Equal([$"{app}s", "verification_codes"], places.Order(StringComparer.Ordinal));
        Assert.Empty(Found(await server.QueryAsync<string>("SELECT body::text FROM identity.outbox_events"), [new("name", Name), new("phone", user.Phone[4..])]));

        void Keep(string time)
        {
            secrets[time + " access token"] = user.AccessToken;
            secrets[time + " refresh token"] = user.RefreshToken;
        }
    }

    /// <summary>The database has a hash of each secret that it knows, and the hash of a code needs the key.</summary>
    [Fact]
    public async Task The_tables_hold_the_hash_of_the_token_and_a_keyed_hash_of_the_code()
    {
        var rider = server.Rider();
        var code = await rider.NewCodeAsync();
        await rider.VerifyAsync(code);

        var token = Assert.Single(await server.QueryAsync<byte[]>(
            $"""
            SELECT refresh_token_hash FROM identity.sessions session JOIN identity.devices device ON device.id = session.device_id
            WHERE device.app_device_id = '{rider.DeviceId}'
            """));
        Assert.Equal(SHA256.HashData(Base64Url.DecodeFromChars(rider.RefreshToken)), token);

        var stored = Assert.Single(await server.QueryAsync<byte[]>(
            $"SELECT code_hash FROM identity.verification_codes WHERE phone = '{rider.Phone}'"));
        var id = Assert.Single(await server.QueryAsync<Guid>($"SELECT id FROM identity.verification_codes WHERE phone = '{rider.Phone}'"));
        var typed = Encoding.ASCII.GetBytes(code);
        Assert.Equal(32, stored.Length);
        Assert.NotEqual(SHA256.HashData(typed), stored);
        Assert.NotEqual(SHA256.HashData([.. id.ToByteArray(bigEndian: true), .. typed]), stored);
    }

    /// <summary>Each secret as text, as the last part of a token alone, and in the forms in which a database or a log writes bytes.</summary>
    private static List<KeyValuePair<string, string>> Forms(Dictionary<string, string> secrets)
    {
        var forms = new List<KeyValuePair<string, string>>
        {
            new("signing key", TaxiHost.SigningKey),
            new("signing key as hex", Convert.ToHexString(Convert.FromBase64String(TaxiHost.SigningKey))),
        };
        foreach (var (name, secret) in secrets)
        {
            forms.Add(new(name, secret));
            if (name.EndsWith("refresh token", StringComparison.Ordinal))
            {
                var bytes = Base64Url.DecodeFromChars(secret);
                forms.Add(new(name + " as hex", Convert.ToHexString(bytes)));
                forms.Add(new(name + ", its secret as hex", Convert.ToHexString(bytes.AsSpan(16, 32))));
                forms.Add(new(name + " as base64", Convert.ToBase64String(bytes)));
            }
            else
            {
                forms.Add(new(name + ", its signature", secret.Split('.')[2]));
            }
        }

        return forms;
    }

    /// <summary>The number of a migration held the digits of a random code once, and the test failed for it.</summary>
    [Fact]
    public void The_search_finds_a_code_and_takes_no_number_of_a_migration_for_one()
    {
        Assert.All(
            ["""{"body":{"code":"122719"}}""", "Your code is 122719.", """{"migration":"20261227190000"}""", "9122719"],
            text => Assert.True(HasCode(text, "122719"), text));
        Assert.False(HasCode("""{"migration_id":"20261227190000_Places"}""", "122719"));
    }

    /// <summary>Six digits also turn up by chance in an identifier, in a hash and in the parts of a second. Those are taken out first.</summary>
    private static bool HasCode(string text, string code) => ByChance().Replace(text, " ").Contains(code, StringComparison.Ordinal);

    [GeneratedRegex(
        @"[0-9a-f]{8}(-[0-9a-f]{4}){3}-[0-9a-f]{12}|[0-9a-f]{16,}|:[0-9]{2}\.[0-9]+|(?<=""migration_id"":"")[0-9]{14}",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex ByChance();

    private static IEnumerable<string> Found(IReadOnlyList<string> texts, IEnumerable<KeyValuePair<string, string>> secrets) =>
        from secret in secrets
        where texts.Any(text => text.Contains(secret.Value, StringComparison.OrdinalIgnoreCase))
        select secret.Key;
}
