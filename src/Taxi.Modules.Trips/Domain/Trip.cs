using Taxi.Shared.Catalog;
using Taxi.Shared.Errors;
using Taxi.Shared.Primitives;
using Taxi.Shared.Tracking;
using Taxi.Shared.Trips;

namespace Taxi.Modules.Trips.Domain;

/// <summary>How the metres of a final fare were found.</summary>
internal enum DistanceMethod
{
    /// <summary>The length of the planned route, because the ride had no point that counts.</summary>
    Planned,

    /// <summary>The way on the roads that the route service found for the points of the ride.</summary>
    Matched,

    /// <summary>The straight lines between the cleaned points of the ride.</summary>
    CleanedPoints,
}

/// <summary>What a trip learned of its silent driver.</summary>
internal enum SignalNews
{
    None,

    /// <summary>The driver has been silent for longer than the minutes of the trip.</summary>
    Lost,

    /// <summary>A place of the driver came again.</summary>
    Back,
}

/// <summary>What a trip keeps of the settings at its request.</summary>
internal sealed record TripTerms(
    int ArrivalRadiusMetres,
    int NoShowWaitMinutes,
    int PaymentAttentionMinutes,
    int SignalAttentionMinutes,
    int CodeLength,
    int CodeMostAttempts,
    int RatingWindowHours);

/// <summary>
/// A trip with everything that must stay as it was (PLAN-16 section 3.1). It is no record, because it holds two
/// places of a person. <see cref="Take"/> is the one place that changes its state, and a test of the code
/// guards that.
/// </summary>
internal sealed class Trip : IRowVersioned
{
    private Trip()
    {
    }

    public required Guid Id { get; init; }

    /// <summary>What people see. The database gives it, and there may be gaps.</summary>
    public long Number { get; private set; }

    public required Guid RiderId { get; init; }

    /// <summary>An estimate starts one trip.</summary>
    public required Guid EstimateId { get; init; }

    public required GeoPoint Pickup { get; init; }

    public required GeoPoint Dropoff { get; init; }

    public required int PlannedMetres { get; init; }

    public required int PlannedSeconds { get; init; }

    /// <summary>An encoded polyline with six decimals.</summary>
    public required string PlannedLine { get; init; }

    /// <summary>The currency of every amount of the trip.</summary>
    public required string Currency { get; init; }

    public required decimal EstimatedFare { get; init; }

    /// <summary>The version that gives the final fare too, also when a newer one is in force.</summary>
    public required Guid FareRuleId { get; init; }

    public required int FareRuleNumber { get; init; }

    public required Guid ServiceTypeId { get; init; }

    public required string ServiceTypeArabic { get; init; }

    public string? ServiceTypeEnglish { get; init; }

    public required int Capacity { get; init; }

    public required DispatchMode DispatchMode { get; init; }

    public required int ArrivalRadiusMetres { get; init; }

    public required int NoShowWaitMinutes { get; init; }

    public required int PaymentAttentionMinutes { get; init; }

    public required int SignalAttentionMinutes { get; init; }

    public required int CodeLength { get; init; }

    public required int CodeMostAttempts { get; init; }

    public required int RatingWindowHours { get; init; }

    public required PaymentMethod PaymentMethod { get; init; }

    public TripState State { get; private set; }

    /// <summary>Who holds the trip, or held it when it ended. Null while it searches.</summary>
    public Guid? DriverId { get; private set; }

    /// <summary>As it was at the acceptance, or null when nobody knew it. The whole name stands in the module Identity alone.</summary>
    public string? DriverFirstName { get; private set; }

    public Guid? VehicleId { get; private set; }

    public string? VehiclePlate { get; private set; }

    public string? VehicleTypeArabic { get; private set; }

    public string? VehicleTypeEnglish { get; private set; }

    public VehicleColour? VehicleColour { get; private set; }

    public string? VehicleMark { get; private set; }

    public required DateTimeOffset RequestedAt { get; init; }

    /// <summary>The request, or the last time that a driver gave the trip back.</summary>
    public DateTimeOffset? SearchingAt { get; private set; }

    public DateTimeOffset? AcceptedAt { get; private set; }

    public DateTimeOffset? ArrivedAt { get; private set; }

    public DateTimeOffset? StartedAt { get; private set; }

    /// <summary>When the ride was over. That can be before its end arrived here, because a phone can wait for its network.</summary>
    public DateTimeOffset? EndedAt { get; private set; }

    /// <summary>When the end arrived here. Null for a trip that the version before PLAN-21 ended: it knew one moment for both.</summary>
    public DateTimeOffset? EndReceivedAt { get; private set; }

    public DateTimeOffset? CompletedAt { get; private set; }

    public DateTimeOffset? CancelledAt { get; private set; }

    public DateTimeOffset? NoDriverFoundAt { get; private set; }

    /// <summary>When the driver reported that the rider did not come.</summary>
    public DateTimeOffset? NoShowReportedAt { get; private set; }

    /// <summary>When staff were told that nobody confirmed the payment.</summary>
    public DateTimeOffset? PaymentAttentionAt { get; private set; }

    /// <summary>When staff were told that the driver is silent, until a place of him comes.</summary>
    public DateTimeOffset? SignalLostAt { get; private set; }

    /// <summary>When staff were told that the code of the trip is locked, until they issue a new one.</summary>
    public DateTimeOffset? CodeLockedAt { get; private set; }

    /// <summary>When staff issued a new code for this driver. It gives the trip a new version, by which the apps know the news.</summary>
    public DateTimeOffset? CodeRenewedAt { get; private set; }

    /// <summary>The metres that counted, whatever their method is.</summary>
    public int? FinalMetres { get; private set; }

    public int? FinalSeconds { get; private set; }

    /// <summary>
    /// What the version before PLAN-21 reads as the method. It knows <see cref="Domain.DistanceMethod.Planned"/> alone and
    /// fails on every other text, so nothing else is ever written here.
    /// </summary>
    public DistanceMethod? MethodForBefore { get; private set; }

    /// <summary>The method of a ride that was measured, or null for a ride of the version before.</summary>
    public DistanceMethod? MeasuredMethod { get; private set; }

    /// <summary>How the final metres were found. Null before the end of the ride.</summary>
    public DistanceMethod? DistanceMethod => MeasuredMethod ?? MethodForBefore;

    /// <summary>The way on the roads, also when it did not count. Null when the route service gave none.</summary>
    public int? MatchedMetres { get; private set; }

    /// <summary>The way between the cleaned points, also when it did not count. Null without a point.</summary>
    public int? CleanedMetres { get; private set; }

    /// <summary>What the route service said of its match, from 0 to 100.</summary>
    public int? MatchConfidence { get; private set; }

    /// <summary>So many points the ride had when it ended.</summary>
    public int? TracePoints { get; private set; }

    /// <summary>So many of them stayed after the cleaning.</summary>
    public int? CleanedPoints { get; private set; }

    /// <summary>So many gaps the final metres go through.</summary>
    public int? BridgedGaps { get; private set; }

    public decimal? FinalFare { get; private set; }

    public decimal? FlagFallPart { get; private set; }

    public decimal? DistancePart { get; private set; }

    public decimal? TimePart { get; private set; }

    public decimal? MinimumPart { get; private set; }

    public decimal? RoundingPart { get; private set; }

    public decimal? ReceivedAmount { get; private set; }

    /// <summary>The final fare less the received amount.</summary>
    public decimal? UncollectedAmount { get; private set; }

    /// <summary>
    /// The number of the invoice, from the completion on. The database gives it with the change of the state, one after
    /// the other and without a gap.
    /// </summary>
    public long? InvoiceNumber { get; private set; }

    public TripActorKind? ConfirmedByKind { get; private set; }

    public Guid? ConfirmedById { get; private set; }

    public TripActorKind? CancelledByKind { get; private set; }

    public Guid? CancelledById { get; private set; }

    /// <summary>Its text stands in the trip event alone.</summary>
    public CancellationReason? CancellationReason { get; private set; }

    public long RowVersion { get; private set; }

    /// <summary>A trip in <see cref="TripState.Requested"/>. The search starts in the same transaction.</summary>
    /// <param name="riderId">Who requests it.</param>
    /// <param name="estimate">What the rider confirmed.</param>
    /// <param name="serviceType">The service type of the estimate as it is now.</param>
    /// <param name="terms">The settings as they are now.</param>
    /// <param name="now">The moment of the request.</param>
    public static Trip Request(Guid riderId, Estimate estimate, ServiceTypeInfo serviceType, TripTerms terms, DateTimeOffset now) => new()
    {
        Id = Guid.CreateVersion7(now),
        RiderId = riderId,
        EstimateId = estimate.Id,
        Pickup = estimate.Pickup,
        Dropoff = estimate.Dropoff,
        PlannedMetres = estimate.DistanceMetres,
        PlannedSeconds = estimate.DurationSeconds,
        PlannedLine = estimate.Line,
        Currency = estimate.Fare.Currency,
        EstimatedFare = estimate.Fare.Amount,
        FareRuleId = estimate.FareRuleId,
        FareRuleNumber = estimate.FareRuleNumber,
        ServiceTypeId = serviceType.Id,
        ServiceTypeArabic = serviceType.Names.Arabic,
        ServiceTypeEnglish = serviceType.Names.English,
        Capacity = serviceType.Capacity,
        DispatchMode = serviceType.Mode,
        ArrivalRadiusMetres = terms.ArrivalRadiusMetres,
        NoShowWaitMinutes = terms.NoShowWaitMinutes,
        PaymentAttentionMinutes = terms.PaymentAttentionMinutes,
        SignalAttentionMinutes = terms.SignalAttentionMinutes,
        CodeLength = terms.CodeLength,
        CodeMostAttempts = terms.CodeMostAttempts,
        RatingWindowHours = terms.RatingWindowHours,
        PaymentMethod = PaymentMethod.Cash,
        RequestedAt = now,
    };

    /// <summary>The first row of its events. It is saved with the trip.</summary>
    public TripEvent Creation() => new()
    {
        Id = Guid.CreateVersion7(RequestedAt),
        TripId = Id,
        ToState = State,
        RowVersion = RowVersion + 1,
        ActorKind = TripActorKind.Rider,
        ActorId = RiderId,
        HappenedAt = RequestedAt,
    };

    /// <summary>
    /// The first three checks of a step, in their order: the caller is a party, the step belongs to this kind of
    /// account, and the state allows it. <see cref="Take"/> asks them again.
    /// </summary>
    public void Check(TripStep step, TripActor actor)
    {
        var rule = TripRules.Of(step);
        // A driver becomes a party by the acceptance.
        if (!IsParty(actor) && (step, actor.Kind) != (TripStep.Accept, TripActorKind.Driver))
        {
            throw new AppException(CommonErrors.NotFound);
        }

        if (!rule.Actors.Contains(actor.Kind))
        {
            throw new AppException(CommonErrors.PermissionDenied);
        }

        if (!rule.From.Contains(State))
        {
            throw new AppException(TripErrors.InvalidTransition);
        }
    }

    /// <summary>
    /// The one function that moves a trip. It asks the checks of <see cref="Check"/> and the guard of the step,
    /// changes the trip, and returns the row for its events. A refusal changes nothing. Null says that there
    /// was nothing left to do: the driver reported a rider who did not come for the second time.
    /// </summary>
    public TripEvent? Take(TripAct act)
    {
        Check(act.Step, act.Actor);
        if (act.Step == TripStep.ReportNoShow && NoShowReportedAt is not null)
        {
            return null;
        }

        var (before, driver) = (State, DriverId);
        var texts = Apply(act);
        State = TripRules.Of(act.Step).To;
        return new()
        {
            Id = Guid.CreateVersion7(act.At),
            TripId = Id,
            Step = act.Step,
            FromState = before,
            ToState = State,
            RowVersion = RowVersion + 1,
            ActorKind = act.Actor.Kind,
            ActorId = act.Actor.AccountId,
            DriverId = act switch
            {
                AcceptAct => DriverId,
                GiveBackAct or { Actor.Kind: TripActorKind.Staff, Step: not TripStep.Cancel } => driver,
                _ => null,
            },
            VehicleId = act is AcceptAct ? VehicleId : null,
            Reason = (act as CancelAct)?.Reason ?? (act as GiveBackAct)?.Reason,
            ReasonText = texts.Reason,
            LowerAmountReason = texts.LowerAmount,
            HappenedAt = act.At,
        };
    }

    /// <summary>The rider, and the driver who holds the trip or held it when it ended. Staff and the system see every trip.</summary>
    public bool IsParty(TripActor actor) => actor.Kind switch
    {
        TripActorKind.Rider => actor.AccountId == RiderId,
        TripActorKind.Driver => actor.AccountId == DriverId,
        _ => true,
    };

    /// <summary>The whole seconds from the start of the ride. A part of a second is dropped.</summary>
    public int SecondsUntil(DateTimeOffset moment) => (int)((moment - StartedAt!.Value).Ticks / TimeSpan.TicksPerSecond);

    /// <summary>The metres that count for the fare: the measured ones, and the planned ones when the ride had no point.</summary>
    public int MetresOf(MeasuredDistance distance) => distance.TracePoints == 0 ? PlannedMetres : distance.Metres;

    /// <summary>Why staff should look at a ride that this act has just ended. A ride can have both reasons.</summary>
    public IReadOnlyList<TripAttention> AttentionAfter(EndAct act)
    {
        var reasons = new List<TripAttention>();
        if (IsFarFrom(EstimatedFare, FinalFare!.Value, act.DifferencePercent))
        {
            reasons.Add(TripAttention.FareDifference);
        }

        if (act.Distance.TracePoints == 0)
        {
            reasons.Add(TripAttention.NoUsablePoints);
        }

        return reasons;
    }

    /// <summary>
    /// Whether a fare is more than so many percent of the estimate away from it, in either direction (C-15 BR-6). It
    /// compares the hundredfold and divides nothing, so exactly the percent is never more, and an estimate may be zero.
    /// </summary>
    public static bool IsFarFrom(decimal estimate, decimal fare, int percent) => Math.Abs(fare - estimate) * 100 > percent * estimate;

    /// <summary>From when the driver may report that the rider did not come. Null before the arrival.</summary>
    public DateTimeOffset? NoShowPossibleFrom => ArrivedAt?.AddMinutes(NoShowWaitMinutes);

    /// <summary>
    /// Notes once that nobody confirmed the payment in the minutes of the trip. They count from the moment at which the
    /// end arrived, and not from the press of a phone that had no network. The state stays. False says that there is
    /// nothing to note.
    /// </summary>
    public bool NoteLatePayment(DateTimeOffset now)
    {
        if (State != TripState.AwaitingPayment || PaymentAttentionAt is not null || now < (EndReceivedAt ?? EndedAt)!.Value.AddMinutes(PaymentAttentionMinutes))
        {
            return false;
        }

        PaymentAttentionAt = now;
        return true;
    }

    /// <summary>
    /// Whether a driver is silent for longer than the minutes of the trip. The time counts from his newest place that
    /// counts, or from the moment at which he took the trip when that is later.
    /// </summary>
    public static bool IsSilent(DateTimeOffset? newestPlaceAt, DateTimeOffset acceptedAt, int minutes, DateTimeOffset now) =>
        now - (newestPlaceAt > acceptedAt ? newestPlaceAt.Value : acceptedAt) > TimeSpan.FromMinutes(minutes);

    /// <summary>
    /// Notes once for each silence that the driver is silent, and takes the note away when he is not any more. The state
    /// stays.
    /// </summary>
    /// <param name="driverId">Whose place it is. Another driver may hold the trip by now.</param>
    /// <param name="newestPlaceAt">The moment of his newest place that counts, or null when he never sent one.</param>
    /// <param name="now">The moment.</param>
    public SignalNews NoteSignal(Guid driverId, DateTimeOffset? newestPlaceAt, DateTimeOffset now)
    {
        if (!State.IsFollowed() || DriverId != driverId
            || IsSilent(newestPlaceAt, AcceptedAt!.Value, SignalAttentionMinutes, now) is var isSilent && isSilent == SignalLostAt is not null)
        {
            return SignalNews.None;
        }

        SignalLostAt = isSilent ? now : null;
        return isSilent ? SignalNews.Lost : SignalNews.Back;
    }

    /// <summary>
    /// Notes once for a code that it is locked, and that staff have to issue a new one. The state stays. False says that
    /// they know it already.
    /// </summary>
    public bool NoteLockedCode(DateTimeOffset now)
    {
        if (!State.TakesCode() || CodeLockedAt is not null)
        {
            return false;
        }

        CodeLockedAt = now;
        return true;
    }

    /// <summary>Notes that staff issued a new code. A state in which no code counts refuses it.</summary>
    public void NoteNewCode(DateTimeOffset now)
    {
        if (!State.TakesCode())
        {
            throw new AppException(TripErrors.InvalidTransition);
        }

        (CodeLockedAt, CodeRenewedAt) = (null, now);
    }

    /// <summary>Until when the rider may rate the trip, this moment included. Null before the completion.</summary>
    public DateTimeOffset? RatingEndsAt => CompletedAt?.AddHours(RatingWindowHours);

    /// <summary>Whether the time for a rating goes on. A trip that has one takes no second one all the same.</summary>
    public bool CanBeRated(DateTimeOffset now) => now <= RatingEndsAt;

    /// <summary>An amount of the trip with its currency.</summary>
    public Money MoneyOf(decimal amount) => new(amount, Currency);

    /// <summary>The guard of a step, and what the trip keeps of it. The guard comes before the first change.</summary>
    /// <returns>The clean texts for the trip event.</returns>
    private (string? Reason, string? LowerAmount) Apply(TripAct act)
    {
        // Staff act for a driver with a reason. It is the first guard of both acts.
        var help = act is { Actor.Kind: TripActorKind.Staff, Step: TripStep.End or TripStep.Complete }
            ? ReasonText.Require(act.HelpReason, "reason")
            : null;
        switch (act)
        {
            case StartSearchAct:
                SearchingAt = act.At;
                break;
            case AcceptAct accept:
                Accept(accept);
                break;
            case EndSearchAct:
                NoDriverFoundAt = act.At;
                break;
            case ArriveAct arrive:
                Arrive(arrive);
                break;
            case StartAct start:
                StartedAt = start.IsCodeRight ? act.At : throw new AppException(TripErrors.CodeWrong);
                break;
            case EndAct end:
                End(end);
                break;
            case CompleteAct complete:
                return (help, Complete(complete));
            case CancelAct cancel:
                return (Cancel(cancel), null);
            case GiveBackAct giveBack:
                return (GiveBack(giveBack), null);
            case ReportNoShowAct:
                ReportNoShow(act.At);
                break;
            default:
                throw new InvalidOperationException($"No trip knows what {act.GetType().Name} does.");
        }

        return (help, null);
    }

    private void Accept(AcceptAct act)
    {
        var refusal = act switch
        {
            { GaveItBack: true } => AcceptOutcome.DriverGaveItBack,
            { HoldsAnotherTrip: true } => AcceptOutcome.DriverHoldsAnotherTrip,
            { Vehicle: null } => AcceptOutcome.VehicleUnknown,
            _ => AcceptOutcome.Done,
        };
        if (refusal != AcceptOutcome.Done)
        {
            throw new AcceptRefusedException(refusal);
        }

        SetVehicle(act.Vehicle);
        (DriverId, DriverFirstName, AcceptedAt) = (act.Actor.AccountId, act.DriverFirstName, act.At);
    }

    private void Arrive(ArriveAct act)
    {
        var distance = act.Place?.MetresTo(Pickup);
        if (distance is null || distance > ArrivalRadiusMetres)
        {
            // Rounded up, so that nobody reads a distance that would be near enough.
            throw new AppException(TripErrors.NotAtPickup) { DistanceMetres = distance is { } metres ? (int)Math.Ceiling(metres) : null };
        }

        ArrivedAt = act.At;
    }

    private void End(EndAct act)
    {
        var fare = act.Fare;
        if (fare.Total.Currency != Currency)
        {
            throw new InvalidOperationException("The final fare has another currency than the trip.");
        }

        var distance = act.Distance;
        (FinalMetres, FinalSeconds) = (MetresOf(distance), SecondsUntil(act.RideEndedAt));
        MethodForBefore = Domain.DistanceMethod.Planned;
        MeasuredMethod = distance switch
        {
            { TracePoints: 0 } => Domain.DistanceMethod.Planned,
            { IsMatched: true } => Domain.DistanceMethod.Matched,
            _ => Domain.DistanceMethod.CleanedPoints,
        };
        (TracePoints, CleanedPoints, BridgedGaps) = (distance.TracePoints, distance.CleanedPoints, distance.BridgedGaps);
        (MatchedMetres, MatchConfidence) = (distance.MatchedMetres, distance.MatchConfidence);
        CleanedMetres = distance.TracePoints == 0 ? null : distance.CleanedMetres;
        (FinalFare, FlagFallPart, DistancePart) = (fare.Total.Amount, fare.FlagFall.Amount, fare.Distance.Amount);
        (TimePart, MinimumPart, RoundingPart) = (fare.Time.Amount, fare.Minimum.Amount, fare.Rounding.Amount);
        (EndedAt, EndReceivedAt) = (act.RideEndedAt, act.At);
    }

    private string? Complete(CompleteAct act)
    {
        const string Field = "received";
        var (due, received) = (FinalFare!.Value, act.Cash.Amount);
        new Validation()
            .Require(received.Currency == Currency, Field, FieldError.UnknownValue)
            .Require(received.Amount >= 0 && received.Amount <= due, Field, FieldError.OutOfRange(0m, due))
            .ThrowIfAny();
        var reason = received.Amount < due ? ReasonText.Require(act.Cash.LowerAmountReason, "lowerAmountReason") : null;
        (ReceivedAmount, UncollectedAmount) = (received.Amount, due - received.Amount);
        (ConfirmedByKind, ConfirmedById, CompletedAt) = (act.Actor.Kind, act.Actor.AccountId, act.At);
        return reason;
    }

    private string? Cancel(CancelAct act)
    {
        var text = CheckReason(act.Reason, act.Text, act.Actor.Kind);
        (CancelledByKind, CancelledById) = (act.Actor.Kind, act.Actor.AccountId);
        (CancellationReason, CancelledAt) = (act.Reason, act.At);
        return text;
    }

    private string? GiveBack(GiveBackAct act)
    {
        var text = CheckReason(act.Reason, act.Text, act.Actor.Kind);
        SetVehicle(null);
        (DriverId, DriverFirstName, AcceptedAt, ArrivedAt) = (null, null, null, null);
        (NoShowReportedAt, SignalLostAt, CodeLockedAt, CodeRenewedAt) = (null, null, null, null);
        // The total search time starts from zero.
        SearchingAt = act.At;
        return text;
    }

    private void ReportNoShow(DateTimeOffset now)
    {
        var left = NoShowPossibleFrom!.Value - now;
        if (left > TimeSpan.Zero)
        {
            throw new AppException(TripErrors.NoShowTooEarly) { RetryAfter = left };
        }

        NoShowReportedAt = now;
    }

    private void SetVehicle(VehicleInfo? vehicle)
    {
        (VehicleId, VehiclePlate, VehicleMark) = (vehicle?.Id, vehicle?.Plate, vehicle?.Mark);
        (VehicleTypeArabic, VehicleTypeEnglish, VehicleColour) = (vehicle?.Type.Arabic, vehicle?.Type.English, vehicle?.Colour);
    }

    /// <summary>Each kind of actor has its own reasons. A text beside a reason that says enough is not kept.</summary>
    private static string? CheckReason(CancellationReason reason, string? text, TripActorKind actor)
    {
        if (CancellationReasons.ActorOf(reason) != actor)
        {
            throw Validation.Failure("reason", FieldError.UnknownValue);
        }

        return CancellationReasons.NeedsText(reason) ? ReasonText.Require(text, "text") : null;
    }
}
