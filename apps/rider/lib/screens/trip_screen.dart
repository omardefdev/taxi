import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:material_ui/material_ui.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_maps/taxi_maps.dart';
import 'package:taxi_rider/components/driver_card.dart';
import 'package:taxi_rider/components/driver_signal.dart';
import 'package:taxi_rider/components/final_fare.dart';
import 'package:taxi_rider/components/map_with_sheet.dart';
import 'package:taxi_rider/components/rating_form.dart';
import 'package:taxi_rider/components/trip_code.dart';
import 'package:taxi_rider/components/trip_words.dart';
import 'package:taxi_rider/screens/cancellation_screen.dart';
import 'package:taxi_rider/state/driver_place.dart';
import 'package:taxi_rider/state/driver_way.dart';
import 'package:taxi_rider/state/map_lead.dart';
import 'package:taxi_rider/state/open_trip.dart';
import 'package:taxi_rider/state/trip_request.dart';
import 'package:taxi_ui/taxi_ui.dart';

/// The place of the trip that the app follows. What it shows follows the state of the trip: the wait for a
/// driver (S-R-08), the trip with its driver (S-R-09), and the payment with the rating (S-R-11). The state comes
/// from the server alone (PLAN-24 sections 3.10 to 3.13, PLAN-25 sections 3.5 to 3.12).
class TripScreen extends ConsumerStatefulWidget {
  const TripScreen({super.key});

  @override
  ConsumerState<TripScreen> createState() => _TripScreenState();
}

class _TripScreenState extends ConsumerState<TripScreen> with Sending {
  static const _near = 16.0;

  final _map = TaxiMapController();
  final _lead = MapLead();
  final _rating = RatingDraft();

  /// The trip stays on the screen while the screen goes away.
  TripAnswer? _trip;
  List<GeoPoint> _plannedLine = const [];
  late final MapView? _opening;

  /// Whether the server said that the time for a rating has ended.
  bool _isRatingClosed = false;

  @override
  void initState() {
    super.initState();
    _take(ref.read(openTripProvider).trip);
    if (_trip case final trip?) {
      _opening = _viewOf(trip);
      _lead.leadTo(_middleOf(_opening!));
    } else {
      // Nothing to show here.
      _opening = null;
      WidgetsBinding.instance.addPostFrameCallback((_) => _goHome());
    }
  }

  @override
  void dispose() {
    _map.dispose();
    _rating.comment.dispose();
    super.dispose();
  }

  void _take(TripAnswer? trip) {
    if (trip != null && trip.id != _trip?.id) {
      _plannedLine = readRouteLine(trip.plannedRoute.line) ?? const [];
    }
    _trip = trip ?? _trip;
  }

  void _onTrip(FollowedTrip now) {
    if (!now.isThere) {
      _goHome();
      return;
    }
    final before = _trip;
    setState(() => _take(now.trip));
    // Each state of a trip has its own points to look at.
    if (before?.state != _trip!.state) {
      _look();
    }
  }

  void _goHome() {
    if (mounted) {
      context.go(Places.home);
    }
  }

  /// While a driver is on the way: the vehicle and the next point of the trip, with the way between them. Otherwise the
  /// whole trip.
  MapView _viewOf(TripAnswer trip) {
    final whole = [trip.pickup, ..._plannedLine, trip.dropoff];
    final vehicle = ref.read(driverPlaceProvider)?.place;
    final way = ref.read(driverWayProvider)?.line ?? const <GeoPoint>[];
    return MapView.whole(switch (trip.state) {
      TripState.accepted ||
      TripState.arrived when vehicle != null => [vehicle, ...way, trip.pickup],
      TripState.arrived => [trip.pickup],
      TripState.inProgress when vehicle != null => [
        vehicle,
        ...way,
        trip.dropoff,
      ],
      _ => whole,
    });
  }

  static GeoPoint _middleOf(MapView view) => view.cameraFor(Size.zero).place;

  void _look() {
    if (_trip case final trip?) {
      final view = _viewOf(trip);
      _lead.leadTo(_middleOf(view));
      _map.show(view);
    }
  }

  void _lookOn() {
    if (_lead.isOfApp) {
      _look();
    }
  }

  /// The rider has seen the end of a trip that has ended. Any other one goes on.
  void _leave() => ref.read(openTripProvider).hasEnded
      ? ref.read(openTripProvider.notifier).letGo()
      : Navigator.of(context).pop();

  Future<void> _rate() async {
    await send(() => ref.read(openTripProvider.notifier).rate(_rating.body));
    if (failure case Refusal(code: ErrorCodes.ratingClosed) when mounted) {
      setState(() => _isRatingClosed = true);
    }
    if (_refusedComment != null) {
      // The words of the server stand below the comment, wherever the sheet is.
      WidgetsBinding.instance.addPostFrameCallback((_) {
        if (_rating.placeOfComment.currentContext case final place?) {
          Scrollable.ensureVisible(place, alignment: 0.5).ignore();
        }
      });
    }
  }

  /// The words of the server about the comment.
  String? get _refusedComment => switch (failure) {
    Refusal(:final problem) => problem.errors?['comment']?.firstOrNull?.message,
    _ => null,
  };

  List<GeoPoint> _lineOf(TripAnswer trip) {
    final way = ref.watch(driverWayProvider)?.line ?? const <GeoPoint>[];
    return switch (trip.state) {
      TripState.accepted || TripState.arrived => way,
      TripState.inProgress when way.isNotEmpty => way,
      _ => _plannedLine,
    };
  }

  List<MapMarker> _markersOf(TripAnswer trip, DriverPlace? driver) => [
    if (trip.state != TripState.inProgress)
      MapMarker(
        id: MarkerKind.start.name,
        place: trip.pickup,
        kind: MarkerKind.start,
      ),
    if (trip.state != TripState.arrived)
      MapMarker(
        id: MarkerKind.end.name,
        place: trip.dropoff,
        kind: MarkerKind.end,
      ),
    if (driver case DriverPlace(:final place, :final direction))
      direction == null
          // Before anything says where it looks, a vehicle on the map would look somewhere.
          ? MapMarker(
              id: MarkerKind.vehicle.name,
              place: place,
              kind: MarkerKind.place,
            )
          : MapMarker.vehicle(
              id: MarkerKind.vehicle.name,
              place: place,
              direction: direction,
            ),
  ];

  @override
  Widget build(BuildContext context) {
    final texts = Texts.of(context);
    forgetFailureWithLanguage();
    ref
      ..listen(openTripProvider, (_, now) => _onTrip(now))
      ..listen(driverPlaceProvider, (_, _) => _lookOn())
      // What is watched rests while another screen covers this one, and this alone would keep it awake.
      ..listen(driverWayProvider, (_, _) => _lookOn(), weak: true);
    final reading = ref.watch(openTripProvider.select((now) => now.failure));
    final isLate = ref.watch(isChannelLateProvider);
    final driver = ref.watch(driverPlaceProvider);
    final isLost = ref.watch(isSignalLostProvider);
    final trip = _trip;
    if (trip == null) {
      return Scaffold(
        body: Center(
          child: CircularProgressIndicator(semanticsLabel: texts.loading),
        ),
      );
    }
    return PopScope(
      canPop: !trip.hasEnded,
      onPopInvokedWithResult: (hasPopped, _) {
        if (!hasPopped) {
          _leave();
        }
      },
      child: Scaffold(
        body: MapWithSheet(
          controller: _map,
          opening: _opening,
          hasPin: false,
          isTyping: MediaQuery.viewInsetsOf(context).bottom > 0,
          onRest: _lead.rest,
          onCovered: _lookOn,
          onOwnLocation: (found) {
            _lead.leave();
            _map.show(MapView.place(found.place, zoom: _near));
          },
          line: _lineOf(trip),
          markers: _markersOf(trip, driver),
          buttons: [
            MapButton(
              icon: Icons.arrow_back,
              label: MaterialLocalizations.of(context).backButtonTooltip,
              onPressed: _leave,
            ),
          ],
          topic: (
            trip.state,
            trip.rating == null,
            _refusedComment == null ? failure : null,
            reading,
            isLate,
            isLost,
          ),
          sheet: [
            // The app reads again by itself, so there is no button for it.
            if (reading is NoAnswer || reading == null && isLate)
              Notice(
                title: reading == null
                    ? texts.connectionLost
                    : texts.noConnection,
                text: texts.reconnecting,
                icon: Icons.sync_problem,
              )
            else if (reading != null)
              FailureNotice(reading),
            if (isLost && driver != null) LostSignalNotice(driver),
            ..._sheetOf(texts, trip),
          ],
          footer: _footerOf(texts, trip),
        ),
      ),
    );
  }

  List<Widget> _sheetOf(Texts texts, TripAnswer trip) => switch (trip.state) {
    TripState.requested ||
    TripState.searching => [_Search(trip), TripFacts(trip, hasPayment: true)],
    TripState.accepted || TripState.arrived || TripState.inProgress => [
      _Title(stateText(texts, trip)),
      if (trip.state == TripState.arrived) Text(texts.driverWaits),
      if (trip.state != TripState.arrived ||
          ref.watch(driverPlaceProvider) == null)
        DrivingTime(trip.state),
      DriverCard(trip),
      const Divider(height: 1),
      TripFacts(trip),
      if (trip.canBeCancelled) _cancelButton(texts),
      const HelpButton(),
    ],
    TripState.awaitingPayment => [
      _Title(stateText(texts, trip)),
      PaymentPart(trip),
      const HelpButton(),
    ],
    TripState.completed => [
      _Title(stateText(texts, trip)),
      PaidPart(trip),
      ..._ratingOf(texts, trip),
    ],
    TripState.noDriverFound => [
      _Title(stateText(texts, trip)),
      Text(texts.noDriverFoundText),
    ],
    TripState.cancelled => [_Title(stateText(texts, trip))],
    TripState.unknown => [_Title(stateText(texts, trip)), TripFacts(trip)],
  };

  List<Widget> _footerOf(Texts texts, TripAnswer trip) => [
    if (trip.isSearching) ...[
      if (trip.canBeCancelled) _cancelButton(texts),
    ] else if (trip.state == TripState.noDriverFound) ...[
      MainButton(
        label: texts.requestAgain,
        onPressed: () => requestTripAgain(ref.read, trip),
      ),
      TextButton(onPressed: _leave, child: Text(texts.backToMap)),
    ] else if (_canRate(trip)) ...[
      MainButton(
        label: texts.sendRating,
        isBusy: isSending,
        onPressed: _rating.stars == 0 ? null : _rate,
      ),
      TextButton(
        onPressed: isSending ? null : _leave,
        child: Text(texts.notNow),
      ),
    ] else if (trip.hasEnded)
      MainButton(label: texts.backToMap, onPressed: _leave)
    else if (CodeAndCall.isNeeded(trip))
      CodeAndCall(trip),
  ];

  Widget _cancelButton(Texts texts) => OutlinedButton(
    onPressed: () => showCancellation(context),
    child: Text(texts.cancelTrip),
  );

  bool _canRate(TripAnswer trip) =>
      trip.state == TripState.completed &&
      trip.rating == null &&
      trip.ratingOpenUntil != null &&
      !_isRatingClosed;

  List<Widget> _ratingOf(Texts texts, TripAnswer trip) {
    final refused = _refusedComment;
    return [
      if (failure case final failure? when refused == null)
        FailureNotice(failure),
      if (trip.rating case final rating?)
        Notice(
          title: texts.ratingThanks,
          icon: Icons.check_circle_outline,
          children: [Stars(rating.stars, isShownOnly: true)],
        )
      else if (_canRate(trip)) ...[
        const Divider(height: 1),
        RatingForm(
          _rating,
          isEnabled: !isSending,
          refused: refused,
          onChanged: () => setState(() {}),
        ),
      ],
    ];
  }
}

class _Title extends StatelessWidget {
  const _Title(this.text);

  final String text;

  @override
  Widget build(BuildContext context) => Semantics(
    header: true,
    liveRegion: true,
    child: Text(text, style: Theme.of(context).textTheme.titleLarge),
  );
}

/// The wait for a driver: a sign that moves, and how long the search has run in the time of the server. The
/// server tells an app no end of it, so none stands here.
class _Search extends ConsumerWidget {
  const _Search(this.trip);

  final TripAnswer trip;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final texts = Texts.of(context);
    final TripMoments(:searchingAt, :requestedAt) = trip.moments;
    return RunningTime(
      since: ref.watch(serverTimeProvider).onPhone(searchingAt ?? requestedAt),
      builder: (context, passed) => Column(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        spacing: Gaps.tiny,
        children: [
          Row(
            spacing: Gaps.small,
            children: [
              Expanded(child: _Title(texts.tripSearching)),
              ExcludeSemantics(child: _SearchSign(passed.inSeconds)),
            ],
          ),
          if (trip.isSearchingAgain) Text(texts.searchingAgain),
          Text(texts.searchTime(timeText(passed))),
        ],
      ),
    );
  }
}

/// Three dots of which another one is full at each [step].
class _SearchSign extends StatelessWidget {
  const _SearchSign(this.step);

  final int step;

  @override
  Widget build(BuildContext context) => Row(
    spacing: Gaps.tiny,
    children: [
      for (var dot = 0; dot < 3; dot++)
        Icon(
          dot == step % 3 ? Icons.circle : Icons.circle_outlined,
          size: Gaps.medium,
          color: Theme.of(context).colorScheme.primary,
        ),
    ],
  );
}
