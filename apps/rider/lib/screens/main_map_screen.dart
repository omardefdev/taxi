import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:material_ui/material_ui.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_maps/taxi_maps.dart';
import 'package:taxi_own_location/taxi_own_location.dart';
import 'package:taxi_rider/components/location_notice.dart';
import 'package:taxi_rider/components/map_with_sheet.dart';
import 'package:taxi_rider/components/point_row.dart';
import 'package:taxi_rider/components/service_choice.dart';
import 'package:taxi_rider/components/trip_words.dart';
import 'package:taxi_rider/rider_places.dart';
import 'package:taxi_rider/state/chosen_place.dart';
import 'package:taxi_rider/state/driver_place.dart';
import 'package:taxi_rider/state/driver_way.dart';
import 'package:taxi_rider/state/open_trip.dart';
import 'package:taxi_rider/state/own_location.dart';
import 'package:taxi_rider/state/place_names.dart';
import 'package:taxi_rider/state/trip_estimate.dart';
import 'package:taxi_rider/state/trip_points.dart';
import 'package:taxi_rider/state/trip_request.dart';
import 'package:taxi_ui/taxi_ui.dart';

/// The main map, «الخريطة الرئيسية» (S-R-05): the home of the rider. While no destination is chosen a pin stands
/// in the middle, and it is the pickup point. With both trip points the sheet has the service types and the
/// button of the request (S-R-07), and with an open trip the way to it. The map waits for nothing but the
/// settings of the app (N-38).
class MainMapScreen extends ConsumerStatefulWidget {
  const MainMapScreen({super.key});

  @override
  ConsumerState<MainMapScreen> createState() => _MainMapScreenState();
}

class _MainMapScreenState extends ConsumerState<MainMapScreen> {
  /// The streets around a point.
  static const _near = 16.0;

  /// The quarter around a place that the phone knows only about.
  static const _about = 14.0;

  final _map = TaxiMapController();
  late final PinNaming _naming;

  /// The point under the pin. Null until the map tells one.
  PlaceOnMap? _pin;

  /// Where the app itself sent the map. A rest at any other place is a move of the rider.
  GeoPoint? _aim;

  /// Whether the map stands where the phone is only about. That sets no pickup point.
  bool _isAbout = false;
  bool _hasRested = false;

  /// Whether the rider has decided where the map looks. From then on no location moves it by itself.
  bool _isDecided = false;

  /// The trip points for which the map was moved.
  TripPoints _followed = const TripPoints();

  /// The view of both points with the route between them, until the rider moves the map.
  MapView? _whole;

  @override
  void initState() {
    super.initState();
    _naming = PinNaming(ref.read(placeNamesProvider), onNamed: _onNamed);
  }

  @override
  void dispose() {
    _naming.stop();
    _map.dispose();
    super.dispose();
  }

  bool get _isOffline => _isOfflineIn(ref.read(profileProvider));

  static bool _isOfflineIn(AsyncValue<AccountProfile> profile) =>
      profile.error is NoAnswer;

  TripPointsKeeper get _keeper => ref.read(tripPointsProvider.notifier);

  void _goTo(GeoPoint place, {bool isAbout = false}) {
    _aim = place;
    _isAbout = isAbout;
    _map.show(MapView.place(place, zoom: isAbout ? _about : _near));
  }

  /// Both points stay free of the sheet, whatever it holds.
  void _showWhole() {
    if (_whole case final whole?) {
      _map.show(whole);
    }
  }

  void _onRest(GeoPoint place) {
    _keeper.middle = place;
    if (_whole case final whole?
        when !isSamePoint(whole.cameraFor(Size.zero).place, place)) {
      _whole = null;
    }
    if (ref.read(tripPointsProvider).areBoth) {
      return;
    }
    if (_hasRested && (_aim == null || !isSamePoint(_aim!, place))) {
      _aim = null;
      _isAbout = false;
      _isDecided = true;
    }
    _hasRested = true;
    if (!ref.read(openTripProvider).isThere) {
      _putPin(place);
    }
  }

  void _putPin(GeoPoint place) {
    final TripPoints(:pickup, :destination) = ref.read(tripPointsProvider);
    if (!_isAbout && pickup != null && isSamePoint(pickup.point, place)) {
      return;
    }
    final pin = PlaceOnMap(place, isUnderPin: true);
    setState(() => _pin = pin);
    _naming.rest(place);
    _keeper.setPickup(_isAbout || destination != null ? null : pin);
  }

  void _onNamed(PlaceOnMap named) {
    setState(() => _pin = named);
    if (ref.read(tripPointsProvider).pickup case final PlaceOnMap pickup
        when pickup.isUnderPin && identical(pickup.point, named.point)) {
      _keeper.setPickup(named);
    }
  }

  /// The first location moves the map, and with it the pin. An accurate one comes after one that is known
  /// only about, and then it counts.
  void _onLocation(OwnLocationState? before, OwnLocationState now) {
    if (now is! OwnLocationFound ||
        _isDecided ||
        ref.read(tripPointsProvider).destination != null) {
      return;
    }
    if (now.isPrecise) {
      _isDecided = true;
      _goTo(now.place);
    } else if (!_isAbout) {
      _goTo(now.place, isAbout: true);
    }
  }

  /// Moves the map to what was chosen on another screen, or cleared here.
  void _follow(TripPoints? _, TripPoints now) {
    final before = _followed;
    _followed = now;
    final TripPoints(:pickup, :destination) = now;
    if (pickup != null && destination != null) {
      if (!identical(pickup.point, before.pickup?.point) ||
          !identical(destination.point, before.destination?.point)) {
        _naming.stop();
        _isDecided = true;
        _lookAtBoth();
      }
      return;
    }
    _whole = null;
    // The pin stands again where the pickup point was.
    final wanted =
        pickup?.point ?? (before.areBoth ? before.pickup!.point : null);
    final middle = _keeper.middle;
    if (wanted != null &&
        (before.areBoth || middle == null || !isSamePoint(middle, wanted))) {
      _isDecided = true;
      _goTo(wanted);
    }
  }

  List<GeoPoint> get _line => switch (ref.read(tripEstimateProvider)) {
    EstimateShown(:final line) => line,
    _ => const [],
  };

  /// Shows both trip points, and the route between them as soon as there is one.
  void _lookAtBoth() {
    final TripPoints(:pickup, :destination) = ref.read(tripPointsProvider);
    _whole = MapView.whole([pickup!.point, ..._line, destination!.point]);
    _showWhole();
  }

  void _onEstimate(TripEstimate? _, TripEstimate now) {
    if (now is EstimateShown && _whole != null) {
      _lookAtBoth();
    }
  }

  /// The app follows a trip, or has let it go: then the home is as it was before.
  void _onTrip(bool? _, bool isThere) {
    if (isThere) {
      _naming.stop();
      _whole = null;
    } else if (ref.read(tripPointsProvider).areBoth) {
      _lookAtBoth();
    } else if (_keeper.middle case final middle?) {
      _putPin(middle);
    }
  }

  Future<void> _request() async {
    final hasTrip = await ref.read(tripRequestProvider.notifier).send();
    // The rider may have gone to another screen in the meantime. The home has the way to the trip.
    if (hasTrip && mounted && (ModalRoute.of(context)?.isCurrent ?? false)) {
      context.push(RiderPlaces.trip).ignore();
    }
  }

  @override
  Widget build(BuildContext context) {
    final texts = Texts.of(context);
    final trip = ref.watch(openTripProvider).trip;
    final points = ref.watch(tripPointsProvider);
    final TripPoints(:pickup, :destination) = trip == null
        ? points
        : const TripPoints();
    final areBoth = trip == null && points.areBoth;
    ref
      ..listen(tripPointsProvider, _follow)
      ..listen(openTripProvider.select((now) => now.isThere), _onTrip)
      ..listen(tripEstimateProvider, _onEstimate)
      // Held for the place of the trip, which comes and goes.
      ..listen(driverPlaceProvider, (_, _) {})
      ..listen(wayMemoryProvider, (_, _) {})
      // Without what reads it on this screen, the phone is not read for this alone.
      ..listen(ownLocationStateProvider, _onLocation, weak: true)
      ..listen(languageProvider, (_, _) => _naming.askAgain())
      // The connection is back.
      ..listen(channelProvider, (_, channel) {
        if (channel == ChannelState.connected && _isOffline) {
          ref.invalidate(profileProvider);
        }
      });
    // With its answer the server says whether the account may still use the app, and the core follows that.
    final isOffline = _isOfflineIn(ref.watch(profileProvider));
    final estimate = ref.watch(tripEstimateProvider);
    final request = ref.watch(tripRequestProvider);
    // While a request is on its way, its points stay what they are.
    final canChange = !request.isSending;
    return Scaffold(
      body: MapWithSheet(
        controller: _map,
        hasPin: trip == null && !areBoth,
        line: areBoth && estimate is EstimateShown ? estimate.line : const [],
        onRest: _onRest,
        onCovered: _showWhole,
        onOwnLocation: (found) {
          _isDecided = true;
          _goTo(found.place, isAbout: !found.isPrecise);
        },
        markers: [
          if (areBoth)
            MapMarker(
              id: MarkerKind.start.name,
              place: pickup!.point,
              kind: MarkerKind.start,
            ),
          if (destination != null)
            MapMarker(
              id: MarkerKind.end.name,
              place: destination.point,
              kind: MarkerKind.end,
            ),
        ],
        buttons: [
          MapButton(
            icon: Icons.person_outline,
            label: texts.profile,
            onPressed: () => context.push(RiderPlaces.profile).ignore(),
          ),
          MapButton(
            icon: Icons.bookmark_outline,
            label: texts.savedAddresses,
            onPressed: () => context.push(RiderPlaces.addresses).ignore(),
          ),
        ],
        topic: areBoth
            ? (estimate.runtimeType, estimate.selected == null, request.failure)
            : trip == null,
        footer: [if (areBoth) RequestButton(onPressed: _request)],
        sheet: [
          if (isOffline)
            FailureNotice(
              const NoAnswer(),
              onTryAgain: () => ref.invalidate(profileProvider),
            )
          else if (ref.watch(isChannelLateProvider))
            Notice(
              title: texts.connectionLost,
              text: texts.reconnecting,
              icon: Icons.sync_problem,
            ),
          if (trip != null)
            _LinkToTrip(trip)
          else ...[
            if (areBoth) RequestNotice(onRequest: _request),
            PointRow(
              label: texts.pickupPoint,
              icon: Icons.trip_origin,
              place: pickup ?? _pin,
              hasDetail: !areBoth,
              whenEmpty: texts.search,
              onChange: canChange
                  ? () => context.push(RiderPlaces.searchPickup).ignore()
                  : null,
              onClear: areBoth && canChange
                  ? () => _keeper.setPickup(null)
                  : null,
              clearLabel: texts.clearPickup,
            ),
            if (pickup == null && _pin != null) Text(texts.moveMapText),
            if (destination != null)
              PointRow(
                label: texts.destination,
                icon: Icons.stop_circle_outlined,
                place: destination,
                hasDetail: !areBoth,
                whenEmpty: texts.search,
                onChange: canChange
                    ? () => context.push(RiderPlaces.searchDestination).ignore()
                    : null,
                onClear: canChange ? () => _keeper.setDestination(null) : null,
                clearLabel: texts.clearDestination,
              )
            else
              MainButton(
                label: texts.whereTo,
                onPressed: () =>
                    context.push(RiderPlaces.searchDestination).ignore(),
              ),
            if (areBoth) ...[
              const ServiceChoice(),
              TextButton(
                onPressed: canChange ? _keeper.clear : null,
                child: Text(texts.startOver),
              ),
            ] else if (destination != null)
              MainButton(
                label: texts.startFromHere,
                onPressed: _pin == null ? null : () => _keeper.setPickup(_pin),
              ),
          ],
          // Both notices together would push its button below the edge.
          if (!areBoth && !isOffline) const LocationNotice(),
        ],
      ),
    );
  }
}

/// The way to the trip that the app follows (PLAN-24 section 3.14).
class _LinkToTrip extends StatelessWidget {
  const _LinkToTrip(this.trip);

  final TripAnswer trip;

  @override
  Widget build(BuildContext context) {
    final texts = Texts.of(context);
    return Notice(
      title: trip.hasEnded ? texts.lastTrip : texts.openTrip,
      text: stateText(texts, trip),
      icon: Icons.local_taxi_outlined,
      children: [
        MainButton(
          label: texts.showTrip,
          onPressed: () => context.push(RiderPlaces.trip).ignore(),
        ),
      ],
    );
  }
}
