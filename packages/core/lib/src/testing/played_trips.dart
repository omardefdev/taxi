import 'dart:async';
import 'dart:math';

import 'package:taxi_core/src/client/taxi_client.dart';
import 'package:taxi_core/src/network/error_codes.dart';
import 'package:taxi_core/src/testing/played_server.dart';

/// The estimates and the trips of the rider of a [PlayedServer]. It refuses for the reasons of the real server,
/// in its order, and the test moves a trip on as the others of that trip would.
final class PlayedTrips {
  PlayedTrips(this._server);

  final PlayedServer _server;

  /// The active service types in their order, each with the fare of every route.
  final List<PlayedServiceType> types = [
    const PlayedServiceType(
      'a0000000-0000-4000-8000-000000000001',
      arabic: 'تجريبي عادي',
      english: 'Sample standard',
      capacity: 4,
      fare: Money(amount: '25000.00', currency: 'SYP'),
    ),
    const PlayedServiceType(
      'a0000000-0000-4000-8000-000000000002',
      arabic: 'تجريبي عائلي',
      english: 'Sample family',
      capacity: 7,
      fare: Money(amount: '41250.50', currency: 'SYP'),
    ),
    const PlayedServiceType(
      'a0000000-0000-4000-8000-000000000003',
      arabic: 'تجريبي كبير',
      english: 'Sample large',
      capacity: 11,
      fare: Money(amount: '1250000.00', currency: 'SYP'),
    ),
  ];

  /// Whether a trip may start at a point.
  bool Function(GeoPoint pickup) isServed = _isServed;

  static bool _isServed(GeoPoint pickup) => true;

  /// Whether the route service is away.
  bool isRouteServiceAway = false;

  /// How long an estimate holds.
  Duration lifeOfEstimate = const Duration(minutes: 5);

  /// Until when the rider gets no estimate, or may request nothing, by the clock of the server.
  DateTime? noEstimateUntil;
  DateTime? noRequestUntil;

  /// Whether the event of a new trip comes before the answer to its request.
  bool tellsFirst = false;

  /// Tells every open channel of the rider what became of a trip. The played channel sets it.
  void Function(PlayedTrip trip)? onChange;

  /// Every trip of the rider, in the order in which they were requested.
  final List<PlayedTrip> all = [];

  List<PlayedTrip> get open => [
    for (final trip in all)
      if (trip.isOpen) trip,
  ];

  /// Every identifier of an estimate and every key of a request. None may be in the log or in a store.
  final List<String> secrets = [];

  final _estimates = <String, _Estimate>{};
  final _answers = <String, (String body, PlayedAnswer answer)>{};
  int _made = 0;

  PlayedAnswer estimate(PlayedRequest request) {
    final EstimateFaresBody(:pickup, :dropoff) = EstimateFaresBody.fromJson(
      request.body,
    );
    if (_metresBetween(pickup, dropoff) < 50) {
      return request.refuse(
        ErrorCodes.validationFailed,
        errors: {
          'dropoff': [
            ProblemField(
              code: 'out_of_range',
              message: request.language == 'en'
                  ? 'The destination must be at least 50 metres from the pickup point.'
                  : 'يجب أن تبعد نقطة الوصول عن نقطة الانطلاق 50 متراً على الأقل.',
            ),
          ],
        },
      );
    }
    if (_limited(request, noEstimateUntil) case final refusal?) {
      return refusal;
    }
    if (!isServed(pickup)) {
      return request.refuse(ErrorCodes.outsideServiceArea);
    }
    if (isRouteServiceAway) {
      return request.refuse(ErrorCodes.temporarilyUnavailable);
    }
    final route = _server.route;
    if (route == null) {
      return request.refuse(ErrorCodes.routeNotFound);
    }
    final endsAt = _server.now.add(lifeOfEstimate);
    return PlayedAnswer.json(
      FareEstimates(
        distanceMetres: route.distanceMetres,
        durationSeconds: route.durationSeconds,
        line: route.line,
        endsAt: endsAt,
        items: [
          for (final type in types)
            FareEstimate(
              id: _keep(_Estimate(type, pickup, dropoff, route, endsAt)),
              serviceTypeId: type.id,
              name: type.nameIn(request.language!),
              capacity: type.capacity,
              fare: type.fare,
            ),
        ],
      ),
    );
  }

  String _keep(_Estimate estimate) {
    final id = _identifier('e');
    _estimates[id] = estimate;
    secrets.add(id);
    return id;
  }

  /// The first answer is kept for its key.
  PlayedAnswer take(PlayedRequest request) {
    final body = '${request.body}';
    final key = request.headers['idempotency-key'];
    if (key == null) {
      return request.refuse(ErrorCodes.validationFailed);
    }
    secrets.add(key);
    if (_answers[key] case (final known, final answer)) {
      return known == body
          ? answer
          : request.refuse('common.idempotency_key_reused');
    }
    final answer = _request(request, RequestTripBody.fromJson(request.body));
    if (answer.status == 201) {
      _answers[key] = (body, answer);
    }
    return answer;
  }

  PlayedAnswer _request(PlayedRequest request, RequestTripBody body) {
    if (open.isNotEmpty) {
      return request.refuse(ErrorCodes.activeTripExists);
    }
    if (_limited(request, noRequestUntil) case final refusal?) {
      return refusal;
    }
    final estimate = _estimates[body.estimateId];
    if (estimate == null) {
      return request.refuse(ErrorCodes.notFound);
    }
    if (!estimate.endsAt.isAfter(_server.now)) {
      return request.refuse(ErrorCodes.estimateExpired);
    }
    if (!types.contains(estimate.type)) {
      return request.refuse(ErrorCodes.serviceTypeUnavailable);
    }
    if (estimate.isUsed) {
      return request.refuse(ErrorCodes.estimateUsed);
    }
    if (!isServed(estimate.pickup)) {
      return request.refuse(ErrorCodes.outsideServiceArea);
    }
    estimate.isUsed = true;
    final trip = add(
      estimate.type,
      pickup: estimate.pickup,
      destination: estimate.destination,
      route: estimate.route,
    );
    if (tellsFirst) {
      onChange?.call(trip);
    } else {
      Timer.run(() => onChange?.call(trip));
    }
    return PlayedAnswer.json(trip.toAnswer(request.language!), status: 201);
  }

  /// A trip that searches, as if its rider had requested it. Nobody is told.
  PlayedTrip add(
    PlayedServiceType type, {
    required GeoPoint pickup,
    required GeoPoint destination,
    RouteFound? route,
  }) {
    final trip = PlayedTrip._(
      _identifier('t'),
      100200 + all.length + 1,
      type,
      pickup: pickup,
      destination: destination,
      route: route ?? _server.route!,
      requestedAt: _server.now,
    );
    all.add(trip);
    secrets.add(trip.id);
    return trip;
  }

  PlayedAnswer listOpen(PlayedRequest request) => PlayedAnswer.json(
    CurrentTripsAnswer(
      items: [
        for (final trip in open.reversed) trip.toAnswer(request.language!),
      ],
    ),
  );

  PlayedAnswer read(PlayedRequest request) =>
      switch (_find(request.uri.pathSegments.last)) {
        final trip? => PlayedAnswer.json(trip.toAnswer(request.language!)),
        null => request.refuse(ErrorCodes.notFound),
      };

  PlayedAnswer cancel(PlayedRequest request) {
    final reason = CancelTripBody.fromJson(request.body).reason;
    final trip = _find(
      request.uri.pathSegments.elementAt(request.uri.pathSegments.length - 2),
    );
    if (trip == null) {
      return request.refuse(ErrorCodes.notFound);
    }
    if (!const {
      TripState.searching,
      TripState.accepted,
      TripState.arrived,
    }.contains(trip.state)) {
      return request.refuse(ErrorCodes.invalidTransition);
    }
    _cancel(trip, TripActorKind.rider, reason);
    return const PlayedAnswer(204, []);
  }

  PlayedTrip? _find(String id) =>
      all.where((trip) => trip.id == id).firstOrNull;

  /// A driver takes the trip.
  void accept(PlayedTrip trip) => _move(trip, TripState.accepted, {
    TripState.searching,
  }, (moments) => moments.acceptedAt = _server.now);

  /// The driver gives the trip back, and the search begins anew.
  void giveBack(PlayedTrip trip) => _move(trip, TripState.searching, {
    TripState.accepted,
    TripState.arrived,
  }, (moments) => moments.searchingAt = _server.now);

  void arrive(PlayedTrip trip) => _move(trip, TripState.arrived, {
    TripState.accepted,
  }, (moments) => moments.arrivedAt = _server.now);

  void start(PlayedTrip trip) => _move(trip, TripState.inProgress, {
    TripState.arrived,
  }, (moments) => moments.startedAt = _server.now);

  void end(PlayedTrip trip) => _move(trip, TripState.awaitingPayment, {
    TripState.inProgress,
  }, (moments) => moments.endedAt = _server.now);

  void complete(PlayedTrip trip) => _move(trip, TripState.completed, {
    TripState.awaitingPayment,
  }, (moments) => moments.completedAt = _server.now);

  /// Nobody took the trip in the whole search time.
  void endSearch(PlayedTrip trip) => _move(trip, TripState.noDriverFound, {
    TripState.searching,
  }, (moments) => moments.noDriverFoundAt = _server.now);

  /// The administration cancels the trip.
  void cancelByStaff(PlayedTrip trip) =>
      _cancel(trip, TripActorKind.staff, CancellationReason.adminOther);

  /// The rider cancels the trip on another phone.
  void cancelElsewhere(PlayedTrip trip) =>
      _cancel(trip, TripActorKind.rider, CancellationReason.riderOther);

  /// The state of [trip] stays, and its version grows, as with a new trip code.
  void touch(PlayedTrip trip) => trip._sequence++;

  void _cancel(PlayedTrip trip, TripActorKind by, CancellationReason reason) {
    trip._cancellation = CancellationAnswer(cancelledBy: by, reason: reason);
    _move(trip, TripState.cancelled, {
      TripState.searching,
      TripState.accepted,
      TripState.arrived,
    }, (moments) => moments.cancelledAt = _server.now);
  }

  void _move(
    PlayedTrip trip,
    TripState to,
    Set<TripState> from,
    void Function(_Moments moments) write,
  ) {
    if (!from.contains(trip.state)) {
      throw StateError('No way leads from ${trip.state.name} to ${to.name}');
    }
    write(trip._moments);
    trip
      .._state = to
      .._sequence += 1;
    onChange?.call(trip);
  }

  PlayedAnswer? _limited(PlayedRequest request, DateTime? until) =>
      until != null && until.isAfter(_server.now)
      ? request.refuse(
          ErrorCodes.rateLimited,
          retryAfter: until.difference(_server.now),
        )
      : null;

  String _identifier(String kind) {
    final number = '${++_made}'.padLeft(12, '0');
    return '${kind == 'e' ? 'e5711a7e' : '7219a11d'}-0000-4000-8000-$number';
  }

  static double _metresBetween(GeoPoint one, GeoPoint other) {
    const metresOfDegree = 111320;
    final north = (one.lat - other.lat) * metresOfDegree;
    final east =
        (one.lng - other.lng) * metresOfDegree * cos(one.lat * pi / 180);
    return sqrt(north * north + east * east);
  }
}

/// One service type with the fare that a test reads.
final class PlayedServiceType {
  const PlayedServiceType(
    this.id, {
    required this.arabic,
    required this.english,
    required this.capacity,
    required this.fare,
  });

  final String id;
  final String arabic;
  final String english;
  final int capacity;
  final Money fare;

  String nameIn(String language) => language == 'en' ? english : arabic;
}

/// One trip of the played server. [PlayedTrips] moves it.
final class PlayedTrip {
  PlayedTrip._(
    this.id,
    this.number,
    this.type, {
    required this.pickup,
    required this.destination,
    required this.route,
    required DateTime requestedAt,
  }) : _moments = _Moments(requestedAt);

  final String id;
  final int number;
  final PlayedServiceType type;
  final GeoPoint pickup;
  final GeoPoint destination;
  final RouteFound route;
  final _Moments _moments;

  TripState _state = TripState.searching;

  /// The first version is the request, and the second one the start of its search.
  int _sequence = 2;
  CancellationAnswer? _cancellation;

  TripState get state => _state;

  int get sequence => _sequence;

  bool get isOpen => !const {
    TripState.completed,
    TripState.cancelled,
    TripState.noDriverFound,
  }.contains(_state);

  TripAnswer toAnswer(String language) => TripAnswer(
    id: id,
    number: number,
    state: _state,
    sequence: _sequence,
    moments: TripMoments(
      requestedAt: _moments.requestedAt,
      searchingAt: _moments.searchingAt,
      acceptedAt: _state == TripState.searching ? null : _moments.acceptedAt,
      arrivedAt: _state == TripState.searching ? null : _moments.arrivedAt,
      startedAt: _moments.startedAt,
      endedAt: _moments.endedAt,
      completedAt: _moments.completedAt,
      cancelledAt: _moments.cancelledAt,
      noDriverFoundAt: _moments.noDriverFoundAt,
    ),
    pickup: pickup,
    dropoff: destination,
    plannedRoute: PlannedRouteAnswer(
      distanceMetres: route.distanceMetres,
      durationSeconds: route.durationSeconds,
      line: route.line,
    ),
    serviceType: TripServiceTypeAnswer(
      id: type.id,
      name: type.nameIn(language),
      capacity: type.capacity,
    ),
    estimatedFare: type.fare,
    paymentMethod: PaymentMethod.cash,
    cancellation: _cancellation,
  );
}

final class _Moments {
  _Moments(this.requestedAt) : searchingAt = requestedAt;

  final DateTime requestedAt;
  DateTime searchingAt;
  DateTime? acceptedAt;
  DateTime? arrivedAt;
  DateTime? startedAt;
  DateTime? endedAt;
  DateTime? completedAt;
  DateTime? cancelledAt;
  DateTime? noDriverFoundAt;
}

final class _Estimate {
  _Estimate(this.type, this.pickup, this.destination, this.route, this.endsAt);

  final PlayedServiceType type;
  final GeoPoint pickup;
  final GeoPoint destination;
  final RouteFound route;
  final DateTime endsAt;
  bool isUsed = false;
}
