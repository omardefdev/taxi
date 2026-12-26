using System.Text.RegularExpressions;
using Taxi.IntegrationTests.Catalog;
using Taxi.IntegrationTests.Staff;
using Taxi.Shared.Catalog;
using Taxi.Shared.Panel;
using Taxi.Shared.Staff;

namespace Taxi.IntegrationTests.Panel;

/// <summary>What holds for every kind of record of the panel: who may open its pages, and the list before its first record.</summary>
public sealed class RecordPageTests(PanelServer server) : IClassFixture<PanelServer>
{
    private static readonly string[] EveryRole = ["SystemAdmin", "OperationsSupervisor", "Accountant", "CustomerService", "Auditor"];

    /// <summary>The address, the permissions to see and to change, and the roles that have them (docs/spec/04-roles-permissions.md).</summary>
    private static readonly Kind[] Kinds =
    [
        new(PanelRoutes.ServiceTypes, Permissions.Catalog.ServiceTypeView, Permissions.Catalog.ServiceTypeManage, HasFlag: true),
        new(PanelRoutes.VehicleTypes, Permissions.Catalog.ServiceTypeView, Permissions.Catalog.VehicleManage, HasFlag: false),
        new(PanelRoutes.Vehicles, Permissions.Catalog.ServiceTypeView, Permissions.Catalog.VehicleManage, HasFlag: true),
        new(PanelRoutes.Zones, Permissions.Catalog.ServiceTypeView, Permissions.Catalog.ZoneManage, HasFlag: true),
        // A draft. What a published version shows, and who publishes, is in FareRulePageTests.
        new(PanelRoutes.FareRules, Permissions.Catalog.ServiceTypeView, Permissions.Catalog.FareRuleManage, HasFlag: false)
        {
            Table = "fare_rule_versions",
            Changers = ["SystemAdmin", "Accountant"],
        },
        new(PanelRoutes.Places, Permissions.Catalog.PlaceManage, Permissions.Catalog.PlaceManage, HasFlag: false)
        {
            Changers = ["SystemAdmin", "OperationsSupervisor", "CustomerService"],
        },
    ];

    public static TheoryData<string> Addresses => [.. Kinds.Select(kind => kind.Address)];

    [Theory]
    [MemberData(nameof(Addresses))]
    public async Task Each_role_sees_and_changes_what_its_permissions_say(string address)
    {
        var kind = Kinds.Single(kind => kind.Address == address);
        var id = await server.AddRecordAsync(address);
        foreach (var role in EveryRole)
        {
            var (person, browser) = await server.SignInAsync(role);
            using (browser)
            {
                var mayChange = kind.Changers.Contains(role);
                var maySee = kind.See != kind.Change || mayChange;
                await AssertAccessAsync(browser, person, kind, id, maySee, mayChange, role);
            }
        }
    }

    [Theory]
    [MemberData(nameof(Addresses))]
    public async Task One_permission_alone_is_enough_for_what_it_says(string address)
    {
        var kind = Kinds.Single(kind => kind.Address == address);
        var id = await server.AddRecordAsync(address);
        var (changer, first) = await server.SignInWithAsync(kind.Change);
        var (other, second) = await server.SignInWithAsync(Permissions.Identity.StaffView);
        using (first)
        using (second)
        {
            await AssertAccessAsync(first, changer, kind, id, maySee: true, mayChange: true, "the permission to change");
            await AssertAccessAsync(second, other, kind, id, maySee: false, mayChange: false, "another permission");
        }

        if (kind.See != kind.Change)
        {
            var (viewer, third) = await server.SignInWithAsync(kind.See);
            using (third)
            {
                await AssertAccessAsync(third, viewer, kind, id, maySee: true, mayChange: false, "the permission to see");
            }
        }
    }

    /// <summary>What a list shows before its first record. The class has a database of its own for it.</summary>
    public sealed class Empty(PanelServer server) : IClassFixture<PanelServer>
    {
        [Theory]
        [MemberData(nameof(Addresses), MemberType = typeof(RecordPageTests))]
        public async Task A_list_without_a_record_says_so_and_leads_to_the_form(string address)
        {
            var kind = Kinds.Single(kind => kind.Address == address);
            var (_, browser) = await server.SignInWithAsync(kind.Change);
            var (_, viewer) = await server.SignInWithAsync(kind.See);
            using (browser)
            using (viewer)
            {
                foreach (var filter in (string[])["", "?text=x&active=yes&page=3"])
                {
                    var page = await browser.OpenAsync(address + filter);
                    Assert.Equal((200, "لا يوجد أي سجل بعد."), (page.Status, page.Notice));
                    Assert.Contains($"href=\"{address}/new\"", page.Html, StringComparison.Ordinal);
                    Assert.False(page.Has("text"));
                }

                var seen = await viewer.OpenAsync(address);
                Assert.Equal((200, "لا يوجد أي سجل بعد."), (seen.Status, seen.Notice));
                Assert.Equal(kind.See == kind.Change, seen.Html.Contains($"href=\"{address}/new\"", StringComparison.Ordinal));
            }
        }
    }

    private async Task AssertAccessAsync(Browser browser, Person person, Kind kind, Guid id, bool maySee, bool mayChange, string who)
    {
        var one = $"{kind.Address}/{id}";
        foreach (var address in (string[])[kind.Address, one])
        {
            var page = await browser.GetAsync(address);
            Assert.Equal((who, address, maySee ? 200 : 303), (who, address, page.Status));
            if (maySee)
            {
                // Nothing in the middle of a page of somebody who may only see changes anything, and no link leads to a form.
                // A list has a form for the flag of each record alone.
                var hasForm = mayChange && (address == one || kind.HasFlag);
                Assert.Equal((who, address, hasForm), (who, address, page.Forms.Any(form => form.IsInTheMiddle && form.IsPost)));
                Assert.Equal((who, address, mayChange), (who, address, Regex.IsMatch(page.Html, $"href=\"{kind.Address}/(new|{id}/delete)\"")));
                Assert.Equal((who, address, address == one && !mayChange), (who, address, page.Values.Count > 0));
            }
        }

        foreach (var address in (string[])[$"{kind.Address}/new", $"{one}/delete"])
        {
            Assert.Equal((who, address, mayChange ? 200 : 303), (who, address, (await browser.GetAsync(address)).Status));
        }

        if (mayChange)
        {
            Assert.Empty(await server.RefusalsAsync(person));
            return;
        }

        await browser.OpenAsync("/admin");
        var token = browser.Page.Forms[0].Hidden.Single(field => field.Name == "__RequestVerificationToken");
        var before = await StateAsync(kind, id);
        List<string> actions = [$"{kind.Address}/new", one, $"{one}/delete"];
        if (kind.HasFlag)
        {
            actions.Add($"{one}/active");
        }

        foreach (var action in actions)
        {
            Assert.Equal((action, "/admin/access-denied"), (action, (await browser.PostAsync(action, token, ("rowVersion", "1"), ("active", "off"))).Location));
        }

        Assert.Equal(before, await StateAsync(kind, id));
        var refusals = await server.RefusalsAsync(person);
        Assert.All(actions, action => Assert.Contains(
            $"POST {action.Replace(id.ToString(), "{id:guid}", StringComparison.Ordinal)} missing_permissions=>{kind.Change}", refusals));
    }

    /// <summary>The version of the record, and how many of its kind there are.</summary>
    private async Task<string> StateAsync(Kind kind, Guid id) => Assert.Single(await server.Staff.QueryAsync<string>(
        $"SELECT concat((SELECT row_version FROM catalog.{kind.Table} WHERE id = '{id}'), ' of ', count(*)) FROM catalog.{kind.Table}"));

    private sealed record Kind(string Address, string See, string Change, bool HasFlag)
    {
        public string Table { get; init; } = Address.Split('/')[^1].Replace('-', '_');

        /// <summary>The roles that have the permission to change.</summary>
        public string[] Changers { get; init; } = ["SystemAdmin", "OperationsSupervisor"];
    }
}
