using Taxi.IntegrationTests.Identity;
using static Taxi.IntegrationTests.Trips.TripHost;

namespace Taxi.IntegrationTests.Trips;

/// <summary>AC-20-h at one moment: the right code of a trip beside somebody who ends it, renews it or types it too.</summary>
public sealed class CodeRaceTests(IdentityServer server) : CodeRaces(server)
{
    [Fact]
    public Task The_right_code_and_a_cancellation() => RaceAsync(
        (id, code) => TypeAsync(id, code),
        async (id, _) => AppUser.Short(await StepAsync(Rider, id, "cancel", new { reason = "rider_changed_mind" })),
        [(Done, Lost, "InProgress ended sealed"), (Lost, "204", "Cancelled ended gone")]);

    [Fact]
    public Task The_right_code_and_a_new_code_of_staff() => RaceAsync(
        (id, code) => TypeAsync(id, code),
        (id, _) => RenewAsync(id),
        [(Done, WrongState, "InProgress ended sealed"), ("422 trips.code_wrong 4", "", "Arrived ended sealed, counts sealed")]);

    [Fact]
    public Task Two_starts_with_the_right_code() => RaceAsync(
        (id, code) => TypeAsync(id, code),
        (id, code) => TypeAsync(id, code),
        [(Done, Lost, "InProgress ended sealed"), (Lost, Done, "InProgress ended sealed")]);
}
