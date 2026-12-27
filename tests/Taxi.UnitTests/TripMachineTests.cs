using Taxi.Modules.Trips.Domain;
using Taxi.Shared.Errors;
using Taxi.Shared.Primitives;
using Taxi.Shared.Trips;

namespace Taxi.UnitTests;

/// <summary>
/// AC-16-d: every state, every step and every actor, against the tables of docs/spec/05-trip-lifecycle.md. A
/// state or a step that is new in the file or in the code fails here.
/// </summary>
public class TripMachineTests
{
    private const string Refused = "trips.invalid_transition";

    private static readonly IReadOnlyList<string[]> Rows =
    [
        .. Repository.Read("docs/spec/05-trip-lifecycle.md").Split('\n')
            .Where(line => line.StartsWith("| ", StringComparison.Ordinal))
            .Select(line => line.Trim().Trim('|').Split('|').Select(cell => cell.Trim()).ToArray()),
    ];

    /// <summary>The states of the first release in the first table of the file, and whether each one is an end state.</summary>
    private static readonly IReadOnlyDictionary<TripState, bool> States =
        Table("Identifier").Where(row => row[4] == "1").ToDictionary(row => Read<TripState>(row[0]), row => row[3] == "Yes");

    /// <summary>The last table but one of the file.</summary>
    private static readonly IReadOnlyDictionary<TripStep, Row> Steps = Table("Step").ToDictionary(
        row => Read<TripStep>(row[0]),
        row => new Row(
            [.. row[2].Split(", ").Select(Read<TripState>)], Read<TripState>(row[3]), [.. row[4].Split(", ").Select(Read<TripActorKind>)]));

    public static TheoryData<string> AllSteps => [.. Enum.GetNames<TripStep>()];

    [Fact]
    public void The_file_names_every_state_and_every_step_of_the_code()
    {
        Assert.Equal(Enum.GetValues<TripState>().Order(), States.Keys.Order());
        Assert.Equal(Enum.GetValues<TripStep>().Order(), Steps.Keys.Order());
        Assert.Equal((9, 10), (States.Count, Steps.Count));
    }

    [Fact]
    public void An_open_trip_is_in_no_end_state_and_a_held_one_is_open()
    {
        Assert.Equal(States.Where(state => !state.Value).Select(state => state.Key).Order(), TripStates.Open.Order());
        Assert.All(States.Keys, state => Assert.Equal(!States[state], state.IsOpen()));
        Assert.Equal(
            [TripState.Accepted, TripState.Arrived, TripState.InProgress, TripState.AwaitingPayment], States.Keys.Where(TripStates.IsHeld).Order());
    }

    [Theory]
    [MemberData(nameof(AllSteps))]
    public void A_step_passes_where_the_table_allows_it_and_is_refused_everywhere_else(string name)
    {
        var step = Enum.Parse<TripStep>(name);
        var rule = Steps[step];
        foreach (var state in States.Keys)
        {
            foreach (var caller in TripSample.Callers)
            {
                var trip = TripSample.In(state);

                var answer = Try(trip, step, caller);

                var expected = ExpectedOf(state, step, caller, rule);
                Assert.True(expected == answer, $"{caller} takes {step} in {state}: {answer} and not {expected}.");
            }
        }
    }

    [Fact]
    public void A_refused_step_changes_nothing()
    {
        foreach (var (state, step, caller) in
            from state in States.Keys from step in Steps.Keys from caller in TripSample.Callers select (state, step, caller))
        {
            var trip = TripSample.In(state);
            var before = TripSample.ValuesOf(trip);

            if (!Try(trip, step, caller).StartsWith("to ", StringComparison.Ordinal))
            {
                Assert.Equal(before, TripSample.ValuesOf(trip));
            }
        }
    }

    [Theory]
    [MemberData(nameof(AllSteps))]
    public void The_event_of_a_step_says_what_happened(string name)
    {
        var step = Enum.Parse<TripStep>(name);
        foreach (var (state, kind) in from state in Steps[step].From from kind in Steps[step].Actors select (state, kind))
        {
            var trip = TripSample.In(state);
            var actor = TripSample.ActorOf(kind);

            var written = trip.Take(TripSample.Act(trip, step, actor))!;

            Assert.Equal((step, state, Steps[step].To), (written.Step, written.FromState, written.ToState));
            Assert.Equal((trip.Id, trip.RowVersion + 1, kind, actor.AccountId), (written.TripId, written.RowVersion, written.ActorKind, written.ActorId));
            // Staff act for the driver, so the row names both.
            var namesTheDriver = step is TripStep.Accept or TripStep.GiveBack || (kind == TripActorKind.Staff && step != TripStep.Cancel);
            Assert.Equal(namesTheDriver ? TripSample.Driver : null, written.DriverId);
            Assert.Equal(step == TripStep.Accept ? TripSample.Vehicle.Id : null, written.VehicleId);
            Assert.Equal(step is TripStep.Cancel or TripStep.GiveBack, written.Reason is not null);
        }
    }

    [Fact]
    public void The_first_row_of_a_trip_is_its_creation()
    {
        var trip = TripSample.In(TripState.Requested);

        var written = trip.Creation();

        Assert.Equal((null, null, TripState.Requested, 1), (written.Step, written.FromState, written.ToState, written.RowVersion));
        Assert.Equal((TripActorKind.Rider, TripSample.Rider, trip.RequestedAt), (written.ActorKind, written.ActorId, written.HappenedAt));
    }

    private static string ExpectedOf(TripState state, TripStep step, TripSample.Caller caller, Row rule)
    {
        var isParty = caller.Name switch
        {
            "rider" or "staff" or "system" => true,
            // Nobody holds a trip that searches, that found nobody, or that was cancelled before an acceptance.
            "driver" => state.IsHeld() || state == TripState.Completed,
            _ => false,
        };
        var takesTheTrip = step == TripStep.Accept && caller.Actor.Kind == TripActorKind.Driver;
        return !isParty && !takesTheTrip ? "common.not_found"
            : !rule.Actors.Contains(caller.Actor.Kind) ? "common.permission_denied"
            : !rule.From.Contains(state) ? Refused
            : $"to {rule.To}";
    }

    private static string Try(Trip trip, TripStep step, TripSample.Caller caller)
    {
        try
        {
            trip.Take(TripSample.Act(trip, step, caller.Actor));
            return $"to {trip.State}";
        }
        catch (AppException refusal)
        {
            return refusal.Error.Code;
        }
    }

    private static IEnumerable<string[]> Table(string firstCell) =>
        Rows.SkipWhile(row => row[0] != firstCell).Skip(2).TakeWhile(row => row[0].StartsWith('`'));

    private static T Read<T>(string cell)
        where T : struct, Enum => Enum.Parse<T>(cell.Trim('`'));

    private sealed record Row(IReadOnlyList<TripState> From, TripState To, IReadOnlyList<TripActorKind> Actors);
}
