using Taxi.Modules.Identity.Application.Staff;
using Taxi.Shared.Errors;
using Taxi.Shared.Requests;
using Taxi.Shared.Staff;

namespace Taxi.IntegrationTests.Staff;

/// <summary>AC-06-e at the level of the services: the setup link, the setup, and the two resets.</summary>
public sealed class SetupTests(StaffServer server) : IClassFixture<StaffServer>
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Opening_the_link_changes_nothing_and_shows_no_secret()
    {
        var userName = StaffServer.NewName();
        var account = await server.CreateAsync(userName, "Accountant");
        var before = await RowsAsync(account.Id);

        for (var time = 0; time < 5; time++)
        {
            Assert.Equal(new StaffSetup(userName, LacksPassword: true, LacksSecondStep: true), await server.FindSetupAsync(account.Link.Token));
        }

        Assert.Equal(before, await RowsAsync(account.Id));
        await server.SetUpAsync(account.Id, userName, account.Link.Token, StaffServer.NewPassword());
    }

    [Fact]
    public async Task The_link_works_for_72_hours_and_not_a_second_longer()
    {
        var account = await server.CreateAsync(StaffServer.NewName(), "Accountant");
        Assert.Equal(server.Clock.GetUtcNow().AddHours(72), account.Link.EndsAt);

        server.Clock.Advance(TimeSpan.FromHours(72) - TimeSpan.FromSeconds(1));
        Assert.NotNull(await server.FindSetupAsync(account.Link.Token));
        var begun = await server.BeginAsync(account.Link.Token, "a long password 1", "a long password 1");

        server.Clock.Advance(TimeSpan.FromSeconds(1));
        Assert.Null(await server.FindSetupAsync(account.Link.Token));
        Assert.Null(await server.BeginAsync(account.Link.Token, "a long password 1"));
        Assert.Null(await server.FinishAsync(account.Link.Token, begun!.Proof!, new AuthenticatorApp(begun.Secret!).Code()));
    }

    [Fact]
    public async Task The_link_ends_with_the_setup_and_with_a_new_link()
    {
        var userName = StaffServer.NewName();
        var account = await server.CreateAsync(userName, "Accountant");
        var second = await server.NewLinkAsync(account.Id);

        Assert.Null(await server.FindSetupAsync(account.Link.Token));
        Assert.Null(await server.BeginAsync(account.Link.Token, "a long password 1", "a long password 1"));
        Assert.False((await server.ViewAsync(account.Id)).HasPassword);

        await server.SetUpAsync(account.Id, userName, second, StaffServer.NewPassword());
        Assert.Null(await server.FindSetupAsync(second));
        Assert.Null(await server.BeginAsync(second, "a long password 1", "a long password 1"));
        Assert.Equal("identity.setup_not_needed", await StaffServer.CodeOfAsync(() => server.NewLinkAsync(account.Id)));
    }

    [Fact]
    public async Task Another_text_and_the_link_of_a_disabled_account_open_nothing()
    {
        var account = await server.CreateAsync(StaffServer.NewName(), "Accountant");
        var other = await server.CreateAsync(StaffServer.NewName(), "Accountant");
        var token = account.Link.Token;

        // The account of one link with the secret of another one, a changed sign, and texts that are none.
        string?[] wrong =
        [
            null, "", "x", new('A', 64), token + "A", token[..^1], (token[0] == 'A' ? 'B' : 'A') + token[1..],
            token[..^1] + (token[^1] == 'A' ? 'B' : 'A'), token[..24] + other.Link.Token[24..], "سارة",
        ];
        foreach (var text in wrong)
        {
            Assert.Null(await server.FindSetupAsync(text));
            Assert.Null(await server.BeginAsync(text, "a long password 1", "a long password 1"));
        }

        Assert.NotNull(await server.FindSetupAsync(token));
        await server.CallAsync<IStaffAccounts>(service => service.DisableAsync(Actor.System, account.Id, Cancellation));
        Assert.Null(await server.FindSetupAsync(token));
        await server.CallAsync<IStaffAccounts>(service => service.EnableAsync(Actor.System, account.Id, Cancellation));
        Assert.Null(await server.FindSetupAsync(token));
    }

    [Theory]
    [InlineData("eleven sign", "password out_of_range")]
    [InlineData("", "password required")]
    [InlineData("123qweasdzxc", "password malformed")]
    [InlineData("QwertyQwerty", "password malformed")]
    [InlineData("twelve signs", null)]
    [InlineData("كلمة طويلة جدا", null)]
    public async Task A_password_is_long_and_not_common_and_nothing_else_is_asked(string password, string? expected)
    {
        var account = await server.CreateAsync(StaffServer.NewName(), "Accountant");

        if (expected is null)
        {
            Assert.Equal(StaffSetupState.AppNeeded, (await server.BeginAsync(account.Link.Token, password, password))!.State);
        }
        else
        {
            Assert.Equal(expected, await RefusedFieldAsync(account.Link.Token, password, password));
            Assert.False((await server.ViewAsync(account.Id)).HasPassword);
        }
    }

    [Fact]
    public async Task A_password_has_at_most_128_characters_and_is_typed_twice()
    {
        var account = await server.CreateAsync(StaffServer.NewName(), "Accountant");
        var token = account.Link.Token;
        var longest = string.Concat(Enumerable.Repeat("0123456789abcdef", 8));

        Assert.Equal("password out_of_range", await RefusedFieldAsync(token, longest + "g", longest + "g"));
        Assert.Equal("passwordAgain malformed", await RefusedFieldAsync(token, longest, longest[1..]));
        Assert.Equal("passwordAgain required", await RefusedFieldAsync(token, longest, null));
        // A mistake while choosing a password is no attempt to guess one.
        Assert.Equal([0], await server.QueryAsync<int>($"SELECT failed_attempts FROM identity.staff_credentials WHERE account_id = '{account.Id}'"));
        Assert.Equal(StaffSetupState.AppNeeded, (await server.BeginAsync(token, longest, longest))!.State);
    }

    [Fact]
    public void The_list_of_common_passwords_has_its_size_and_only_long_ones()
    {
        var list = Support.Repository.Read("src/Taxi.Modules.Identity/Infrastructure/CommonPasswords.txt").Split('\n', StringSplitOptions.RemoveEmptyEntries);

        Assert.Equal(10_000, list.Distinct().Count());
        Assert.All(list, password => Assert.InRange(password.Length, PasswordRules.Shortest, PasswordRules.Longest));
        Assert.All(list, password => Assert.Equal(password.ToLowerInvariant(), password));
    }

    [Fact]
    public async Task The_setup_gives_ten_recovery_codes_and_a_sign_in()
    {
        var userName = StaffServer.NewName();
        var account = await server.CreateAsync(userName, "Accountant");
        var password = StaffServer.NewPassword();

        var begun = await server.BeginAsync(account.Link.Token, password, password);
        Assert.Equal(StaffSetupState.AppNeeded, begun!.State);
        Assert.Equal(
            $"otpauth://totp/Taxi%3A{userName}?secret={begun.Secret!.Replace(" ", "", StringComparison.Ordinal)}&issuer=Taxi", begun.SecretAddress);
        Assert.Empty(begun.RecoveryCodes);
        // Not before the app has shown that it works.
        Assert.Null(await server.PasswordAsync(userName, password));

        var app = new AuthenticatorApp(begun.Secret);
        var again = await server.FinishAsync(account.Link.Token, begun.Proof!, app.WrongCode());
        Assert.Equal((StaffSetupState.AppNeeded, begun.Secret), (again!.State, again.Secret));
        Assert.False((await server.ViewAsync(account.Id)).HasSecondStep);

        var done = await server.FinishAsync(account.Link.Token, again.Proof!, app.Code(), Language.English);
        Assert.Equal(StaffSetupState.Done, done!.State);
        Assert.Equal(10, done.RecoveryCodes.Distinct().Count());
        Assert.Null(done.Secret);
        var view = await server.ViewAsync(account.Id);
        Assert.Equal((true, true, Language.English), (view.HasPassword, view.HasSecondStep, view.Language));

        var person = new Person { Id = account.Id, UserName = userName, Password = password, App = app, RecoveryCodes = done.RecoveryCodes };
        Assert.NotNull(await server.SignInAsync(person));
        Assert.Equal(
            [
                "identity.password.set password=>",
                "identity.second_step.set_up second_step=> recovery_codes=>",
                "identity.setup_link.created setup_link=>",
                "identity.staff.sign_in_failed reason=>setup_unfinished",
                "identity.staff.signed_in second_step=>authenticator_app",
                "identity.staff_account.changed language=ar>en",
                $"identity.staff_account.created user_name=>{userName} name=>سارة حداد roles=>Accountant",
            ],
            await server.RecordedAsync(account.Id.ToString()));
    }

    [Fact]
    public async Task A_setup_that_was_left_goes_on_with_a_proof_of_the_password()
    {
        var account = await server.CreateAsync(StaffServer.NewName(), "Accountant");
        var password = StaffServer.NewPassword();
        var first = await server.BeginAsync(account.Link.Token, password, password);

        var setup = await server.FindSetupAsync(account.Link.Token);
        Assert.Equal((false, true), (setup!.LacksPassword, setup.LacksSecondStep));
        Assert.Equal(StaffSetupState.Refused, (await server.BeginAsync(account.Link.Token, password + "x"))!.State);
        var second = await server.BeginAsync(account.Link.Token, password);
        Assert.Equal((StaffSetupState.AppNeeded, first!.Secret), (second!.State, second.Secret));

        // The proof of another account does not finish this setup.
        var other = await server.CreateAsync(StaffServer.NewName(), "Accountant");
        var others = await server.BeginAsync(other.Link.Token, password, password);
        var code = new AuthenticatorApp(first.Secret!).Code();
        Assert.Equal(StaffSetupState.Refused, (await server.FinishAsync(account.Link.Token, others!.Proof!, code))!.State);
        Assert.Equal(StaffSetupState.Done, (await server.FinishAsync(account.Link.Token, second.Proof!, code))!.State);
    }

    [Fact]
    public async Task Wrong_proofs_in_the_setup_lock_the_account()
    {
        var person = await server.JoinAsync("Accountant");
        await ResetSecondStepAsync(person.Id);
        var token = await server.NewLinkAsync(person.Id);

        for (var attempt = 0; attempt < 5; attempt++)
        {
            Assert.Equal(StaffSetupState.Refused, (await server.BeginAsync(token, "not the password"))!.State);
        }

        Assert.Equal(StaffSetupState.Refused, (await server.BeginAsync(token, person.Password))!.State);
        server.Clock.Advance(TimeSpan.FromMinutes(15));
        Assert.Equal(StaffSetupState.AppNeeded, (await server.BeginAsync(token, person.Password))!.State);
    }

    [Fact]
    public async Task A_reset_password_is_set_again_through_a_new_link_with_a_proof_of_the_second_step()
    {
        var person = await server.JoinAsync("Accountant");
        var session = await server.SignInAsync(person);

        await server.CallAsync<IStaffAccounts>(service => service.ResetPasswordAsync(Actor.System, person.Id, Cancellation));
        Assert.Equal(["PasswordChanged"], await EndOfAsync(session));
        Assert.Null(await server.PasswordAsync(person.UserName, person.Password));

        var token = await server.NewLinkAsync(person.Id);
        var setup = await server.FindSetupAsync(token);
        Assert.Equal((true, false), (setup!.LacksPassword, setup.LacksSecondStep));
        var password = StaffServer.NewPassword();
        // Without the second step the link alone sets no password.
        Assert.Equal(StaffSetupState.Refused, (await server.BeginAsync(token, password, password, person.App.WrongCode()))!.State);
        Assert.Equal(StaffSetupState.Refused, (await server.BeginAsync(token, password, password))!.State);
        Assert.False((await server.ViewAsync(person.Id)).HasPassword);

        var done = await server.BeginAsync(token, password, password, person.App.Code());
        Assert.Equal(StaffSetupState.Done, done!.State);
        Assert.Empty(done.RecoveryCodes);
        Assert.Null(await server.FindSetupAsync(token));
        Assert.Null(await server.PasswordAsync(person.UserName, person.Password));
        Assert.NotNull(await server.SignInAsync(person, password));
        Assert.NotNull(await server.SignInAsync(person, password, person.RecoveryCodes[0]));
    }

    [Fact]
    public async Task A_reset_second_step_is_set_up_again_through_a_new_link_with_a_proof_of_the_password()
    {
        var person = await server.JoinAsync("Accountant");
        var session = await server.SignInAsync(person);
        var halfway = await server.PasswordAsync(person.UserName, person.Password);

        await ResetSecondStepAsync(person.Id);
        Assert.Equal(["SecondStepChanged"], await EndOfAsync(session));
        Assert.Null(await server.CodeAsync(halfway!, person.App.Code()));

        var token = await server.NewLinkAsync(person.Id);
        var begun = await server.BeginAsync(token, person.Password);
        var app = new AuthenticatorApp(begun!.Secret!);
        var done = await server.FinishAsync(token, begun.Proof!, app.Code());
        Assert.Equal((StaffSetupState.Done, 10), (done!.State, done.RecoveryCodes.Count));

        Assert.Empty(done.RecoveryCodes.Intersect(person.RecoveryCodes));
        Assert.Null(await server.SignInAsync(person));
        Assert.Null(await server.SignInAsync(person, code: person.RecoveryCodes[0]));
        Assert.Null(await server.CodeAsync(halfway!, app.Code()));
        Assert.NotNull(await server.SignInAsync(person, code: app.Code()));
        Assert.NotNull(await server.SignInAsync(person, code: done.RecoveryCodes[9]));
    }

    private Task ResetSecondStepAsync(Guid id) =>
        server.CallAsync<IStaffAccounts>(service => service.ResetSecondStepAsync(Actor.System, id, Cancellation));

    private Task<List<string>> EndOfAsync(Guid? session) =>
        server.QueryAsync<string>($"SELECT end_reason FROM identity.staff_sessions WHERE id = '{session}' AND ended_at IS NOT NULL");

    private Task<List<string>> RowsAsync(Guid id) => server.QueryAsync<string>(
        $"""
        SELECT concat(account::text, credentials::text, (SELECT count(*) FROM identity.outbox_events WHERE body ->> 'subjectId' = '{id}'))
        FROM identity.staff_accounts AS account JOIN identity.staff_credentials AS credentials ON credentials.account_id = account.id
        WHERE account.id = '{id}'
        """);

    private async Task<string> RefusedFieldAsync(string token, string? password, string? again)
    {
        var refusal = await Assert.ThrowsAsync<AppException>(() => server.BeginAsync(token, password, again));
        var field = Assert.Single(refusal.Fields!);
        return $"{field.Key} {Assert.Single(field.Value).Code}";
    }
}
