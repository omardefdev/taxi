using System.Collections.Concurrent;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Taxi.IntegrationTests.Support;
using Taxi.Modules.Admin.Application;
using Taxi.Modules.Identity.Domain;
using Taxi.Shared.Staff;

namespace Taxi.IntegrationTests.Staff;

/// <summary>AC-06-f at the level of the services: the two steps, the lock, and what a refusal tells.</summary>
public sealed class SignInTests(StaffServer server) : IClassFixture<StaffServer>
{
    private const string Wrong = "not the password";

    private static readonly TimeSpan Second = TimeSpan.FromSeconds(1);

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_right_password_alone_opens_no_session()
    {
        var person = await server.JoinAsync("Accountant");

        var proof = await server.PasswordAsync(person.UserName.ToUpperInvariant(), person.Password);

        Assert.Equal(person.Id, proof!.AccountId);
        Assert.Equal([0L], await SessionsAsync(person));
        Assert.Null(await server.CodeAsync(proof, person.App.WrongCode()));
        Assert.Null(await server.CodeAsync(proof, null));
        Assert.Null(await server.CodeAsync(new(person.Id, "a guess"), person.App.Code()));
        Assert.Null(await server.CodeAsync(new(Guid.NewGuid(), proof.Stamp), person.App.Code()));
        Assert.Equal([0L], await SessionsAsync(person));

        Assert.NotNull(await server.CodeAsync(proof, person.App.Code()));
        Assert.Equal([1L], await SessionsAsync(person));
    }

    [Fact]
    public async Task A_code_may_have_arabic_digits_and_spaces()
    {
        var person = await server.JoinAsync("Accountant");
        var code = person.App.Code();

        var arabic = string.Concat(code.Select(digit => (char)('\u0660' + (digit - '0'))));

        Assert.NotNull(await server.SignInAsync(person, code: $" {arabic[..3]} {arabic[3..]} "));
    }

    [Fact]
    public async Task A_recovery_code_works_once()
    {
        var person = await server.JoinAsync("Accountant");
        var (first, second, third) = (person.RecoveryCodes[0], person.RecoveryCodes[1], person.RecoveryCodes[2]);

        Assert.NotNull(await server.SignInAsync(person, code: first));
        Assert.Null(await server.SignInAsync(person, code: first));
        // As a person types it from paper.
        Assert.NotNull(await server.SignInAsync(person, code: second.Replace("-", " ", StringComparison.Ordinal).ToLowerInvariant()));
        Assert.Null(await server.SignInAsync(person, code: second));

        // Also when two servers get it at the same moment.
        var proof = await server.PasswordAsync(person.UserName, person.Password);
        var answers = await Task.WhenAll(server.CodeAsync(proof!, third), server.CodeAsync(proof!, third));
        Assert.Single(answers, answer => answer is not null);
        Assert.Equal(3, (await server.RecordedAsync(person.Id.ToString())).Count(entry => entry == "identity.staff.signed_in second_step=>recovery_code"));
    }

    [Fact]
    public async Task Five_wrong_passwords_lock_the_account_for_fifteen_minutes()
    {
        var person = await server.JoinAsync("Accountant");
        for (var attempt = 0; attempt < 4; attempt++)
        {
            Assert.Null(await server.PasswordAsync(person.UserName, Wrong));
        }

        // Four are not enough, and a right password alone does not begin the count again.
        Assert.NotNull(await server.PasswordAsync(person.UserName, person.Password));
        Assert.Null(await server.PasswordAsync(person.UserName, Wrong));
        Assert.Null(await server.PasswordAsync(person.UserName, person.Password));

        server.Clock.Advance(TimeSpan.FromMinutes(15) - Second);
        Assert.Null(await server.PasswordAsync(person.UserName, person.Password));
        server.Clock.Advance(Second);
        Assert.NotNull(await server.SignInAsync(person));
    }

    [Fact]
    public async Task Wrong_codes_of_both_kinds_count_as_well_and_a_complete_sign_in_begins_again()
    {
        var person = await server.JoinAsync("Accountant");
        var proof = await server.PasswordAsync(person.UserName, person.Password);
        await FailFourTimesAsync();
        Assert.NotNull(await server.CodeAsync(proof!, person.App.Code()));

        await FailFourTimesAsync();
        Assert.Null(await server.CodeAsync(proof!, person.App.WrongCode()));
        // Locked in the middle: the first step was right, and the second one is right now.
        Assert.Null(await server.CodeAsync(proof!, person.App.Code()));
        Assert.Null(await server.CodeAsync(proof!, person.RecoveryCodes[0]));

        server.Clock.Advance(TimeSpan.FromMinutes(15));
        // The refused attempts did not use the recovery code up.
        Assert.NotNull(await server.CodeAsync(proof!, person.RecoveryCodes[0]));

        async Task FailFourTimesAsync()
        {
            Assert.Null(await server.PasswordAsync(person.UserName, Wrong));
            Assert.Null(await server.CodeAsync(proof!, person.App.WrongCode()));
            Assert.Null(await server.CodeAsync(proof!, "AAAAA-AAAAA"));
            Assert.Null(await server.CodeAsync(proof!, ""));
        }
    }

    [Fact]
    public async Task The_lock_follows_the_settings_of_the_moment()
    {
        var person = await server.JoinAsync("Accountant");
        await FailAsync(person, 2);
        await ChangeAsync("cfg.auth.staff_lockout_attempts", "3", 0);
        await ChangeAsync("cfg.auth.staff_lockout_min", "5", 0);
        try
        {
            await FailAsync(person, 1);
            Assert.Null(await server.PasswordAsync(person.UserName, person.Password));
            server.Clock.Advance(TimeSpan.FromMinutes(5) - Second);
            Assert.Null(await server.PasswordAsync(person.UserName, person.Password));
            server.Clock.Advance(Second);
            Assert.NotNull(await server.SignInAsync(person));
        }
        finally
        {
            await ChangeAsync("cfg.auth.staff_lockout_attempts", "5", 1);
            await ChangeAsync("cfg.auth.staff_lockout_min", "15", 1);
        }
    }

    [Fact]
    public async Task Attempts_during_a_lock_do_not_make_it_longer()
    {
        var person = await server.JoinAsync("Accountant");
        await FailAsync(person, 5);
        for (var minute = 0; minute < 14; minute++)
        {
            server.Clock.Advance(TimeSpan.FromMinutes(1));
            await FailAsync(person, 1);
        }

        server.Clock.Advance(TimeSpan.FromMinutes(1));
        Assert.NotNull(await server.SignInAsync(person));
    }

    [Fact]
    public async Task Each_of_the_five_wrong_sign_ins_has_the_same_answer_and_the_same_work()
    {
        var hasher = new CountingHasher();
        await using var host = server.Start(builder => builder.ConfigureServices(
            services => services.AddSingleton<IPasswordHasher<StaffCredentials>>(hasher)));
        var known = await server.JoinAsync("Accountant");
        var disabled = await server.JoinAsync("Accountant");
        await server.CallAsync<IStaffAccounts>(service => service.DisableAsync(Actor.System, disabled.Id, Cancellation));
        var locked = await server.JoinAsync("Accountant");
        await FailAsync(locked, 5);
        var unfinished = StaffServer.NewName();
        var unfinishedId = (await server.CreateAsync(unfinished, "Accountant")).Id;
        var typed = "typed " + Guid.NewGuid().ToString("N");

        (string UserName, string Password)[] cases =
        [
            (typed[..20], known.Password), (typed, known.Password), (known.UserName, Wrong), (disabled.UserName, disabled.Password),
            (unfinished, known.Password), (locked.UserName, locked.Password),
        ];
        foreach (var (userName, password) in cases)
        {
            hasher.Verified.Clear();
            Assert.Null(await server.PasswordAsync(userName, password, host));
            // One hash of the same form, so of the same cost, and with what was typed.
            Assert.Equal(password, Assert.Single(hasher.Verified).Password);
            Assert.Equal(CostOf(CountingHasher.Real.HashPassword(new(), "x")), CostOf(hasher.Verified.Single().Hash));
        }

        // Only the audit log tells them apart.
        Assert.Equal(["wrong_password"], await ReasonsAsync(known.Id.ToString()));
        Assert.Equal(["account_disabled"], await ReasonsAsync(disabled.Id.ToString()));
        Assert.Equal(["setup_unfinished"], await ReasonsAsync(unfinishedId.ToString()));
        Assert.Equal(["account_locked", "wrong_password"], await ReasonsAsync(locked.Id.ToString()));
        Assert.Equal(["unknown_user_name"], await ReasonsAsync("unknown"));
        Assert.Equal([0L], await server.QueryAsync<long>($"SELECT count(*) FROM identity.outbox_events WHERE body::text LIKE '%{typed[6..20]}%'"));
    }

    [Fact]
    public async Task A_disabled_account_and_a_changed_password_end_a_sign_in_that_is_halfway()
    {
        var person = await server.JoinAsync("Accountant");
        var proof = await server.PasswordAsync(person.UserName, person.Password);
        await server.CallAsync<IStaffAccounts>(service => service.DisableAsync(Actor.System, person.Id, Cancellation));
        Assert.Null(await server.CodeAsync(proof!, person.App.Code()));
        await server.CallAsync<IStaffAccounts>(service => service.EnableAsync(Actor.System, person.Id, Cancellation));
        await server.CallAsync<IStaffAccounts>(service => service.ResetPasswordAsync(Actor.System, person.Id, Cancellation));
        var password = StaffServer.NewPassword();
        await server.BeginAsync(await server.NewLinkAsync(person.Id), password, password, person.App.Code());

        Assert.Null(await server.CodeAsync(proof!, person.App.Code()));
        Assert.Equal(["account_disabled", "first_step_outdated"], await ReasonsAsync(person.Id.ToString()));
        Assert.NotNull(await server.SignInAsync(person, password));
    }

    [Fact]
    public async Task The_second_step_and_a_recovery_code_survive_a_change_of_each_key()
    {
        var person = await server.JoinAsync("Accountant");
        var newKey = TaxiHost.NewKey();
        try
        {
            // The steps of docs/dev/README.md section 6.
            await AssertSignsInAsync(0, TaxiHost.PanelKey, newKey);
            await AssertSignsInAsync(1, newKey, TaxiHost.PanelKey);
            await AssertSignsInAsync(2, newKey);
            await AssertSignsInAsync(3, newKey, signingKey: TaxiHost.NewKey());
        }
        finally
        {
            await AssertSignsInAsync(4, TaxiHost.PanelKey, newKey);
        }

        async Task AssertSignsInAsync(int step, string current, string? previous = null, string? signingKey = null)
        {
            await using var host = server.Start(builder =>
            {
                builder.UseSetting("Identity:PanelKeys:Current", current);
                builder.UseSetting("Identity:PanelKeys:Previous", previous);
                builder.UseSetting("Identity:SigningKeys:Current", signingKey ?? TaxiHost.SigningKey);
            });
            Assert.NotNull(await server.SignInAsync(person, host: host));
            Assert.NotNull(await server.SignInAsync(person, code: person.RecoveryCodes[step], host: host));
        }
    }

    [Fact]
    public async Task The_secrets_of_one_account_do_not_open_in_the_row_of_another()
    {
        var victim = await server.JoinAsync("SystemAdmin");
        var thief = await server.JoinAsync("Accountant");
        await server.ExecuteAsync(
            $"""
            UPDATE identity.staff_credentials AS theirs SET authenticator_key = mine.authenticator_key, recovery_codes = mine.recovery_codes
            FROM identity.staff_credentials AS mine WHERE theirs.account_id = '{victim.Id}' AND mine.account_id = '{thief.Id}'
            """);

        await Assert.ThrowsAnyAsync<Exception>(() => server.SignInAsync(victim, code: thief.App.Code()));
        await Assert.ThrowsAnyAsync<Exception>(() => server.SignInAsync(victim, code: thief.RecoveryCodes[0]));
        Assert.Equal([0L], await SessionsAsync(victim));
    }

    private static string CostOf(string hash) => Convert.ToHexString(Convert.FromBase64String(hash).AsSpan(0, 13));

    private Task<List<long>> SessionsAsync(Person person) =>
        server.QueryAsync<long>($"SELECT count(*) FROM identity.staff_sessions WHERE account_id = '{person.Id}'");

    private async Task FailAsync(Person person, int times)
    {
        for (var attempt = 0; attempt < times; attempt++)
        {
            Assert.Null(await server.PasswordAsync(person.UserName, Wrong));
        }
    }

    private Task ChangeAsync(string key, string value, long rowVersion) =>
        server.CallAsync<SettingService>(service => service.ChangeAsync(new(key, "global", value, rowVersion), Cancellation));

    /// <summary>The reasons of the refused sign-ins of an account, without the ones that repeat.</summary>
    private async Task<List<string>> ReasonsAsync(string subjectId) =>
        [.. (await server.RecordedAsync(subjectId))
            .Where(entry => entry.StartsWith("identity.staff.sign_in_failed", StringComparison.Ordinal))
            .Select(entry => entry[(entry.IndexOf('>', StringComparison.Ordinal) + 1)..]).Distinct()];

    private sealed class CountingHasher : IPasswordHasher<StaffCredentials>
    {
        public static PasswordHasher<StaffCredentials> Real { get; } = new();

        public ConcurrentQueue<(string Hash, string Password)> Verified { get; } = new();

        public string HashPassword(StaffCredentials user, string password) => Real.HashPassword(user, password);

        public PasswordVerificationResult VerifyHashedPassword(StaffCredentials user, string hashedPassword, string providedPassword)
        {
            Verified.Enqueue((hashedPassword, providedPassword));
            return Real.VerifyHashedPassword(user, hashedPassword, providedPassword);
        }
    }
}
