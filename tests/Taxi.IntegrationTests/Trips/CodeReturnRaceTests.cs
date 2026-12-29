using Taxi.IntegrationTests.Identity;
using static Taxi.IntegrationTests.Trips.TripHost;

namespace Taxi.IntegrationTests.Trips;

/// <summary>AC-20-h at one moment: the driver gives the trip back while its code is locked or renewed.</summary>
public sealed class CodeReturnRaceTests(IdentityServer server) : CodeRaces(server)
{
    /// <summary>The last attempt goes, and the driver gives the trip back.</summary>
    [Fact]
    public Task A_wrong_code_that_locks_and_a_return() => RaceAsync(
        (id, code) => TypeAsync(id, ChosenDigits.OtherThan(code)),
        async (id, _) => AppUser.Short(await StepAsync(Driver, id, "cancel", new { reason = "driver_emergency" })),
        [("422 trips.code_wrong 0", "204", "Searching ended sealed told"), ("404 common.not_found", "204", "Searching ended sealed")],
        prepare: "UPDATE trips.trip_codes SET attempts_left = 1");

    [Fact]
    public Task A_new_code_of_staff_and_a_return() => RaceAsync(
        (id, _) => RenewAsync(id),
        async (id, _) => AppUser.Short(await StepAsync(Driver, id, "cancel", new { reason = "driver_emergency" })),
        [("", "204", "Searching ended sealed, ended sealed"), (WrongState, "204", "Searching ended sealed")]);
}
