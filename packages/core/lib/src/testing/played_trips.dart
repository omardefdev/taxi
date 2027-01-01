import 'dart:async';
import 'dart:math';

import 'package:taxi_core/src/client/realtime_events.dart';
import 'package:taxi_core/src/client/taxi_client.dart';
import 'package:taxi_core/src/network/error_codes.dart';
import 'package:taxi_core/src/testing/played_driver.dart';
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

  /// Tells every open channel of the rider that a trip has a new code.
  void Function(PlayedTrip trip)? onCode;

  /// Tells every open channel of the rider where the driver of a trip is.
  void Function(PlayedTrip trip, DriverLocationUpdated place)? onPlace;

  /// How long a completed trip can be rated.
  Duration ratingWindow = const Duration(days: 7);

  /// Every trip of the rider, in the order in which they were requested.
  final List<PlayedTrip> all = [];

  List<PlayedTrip> get open => [
    for (final trip in all)
      if (trip.isOpen) trip,
  ];

  /// What is a person's or opens something: identifiers, keys, numbers, codes, plates, places of a driver and
  /// comments. None may be in the log or in a store.
  final List<String> secrets = [];

  final _estimates = <String, _Estimate>{};
  final _answers = <String, (String body, PlayedAnswer answer)>{};
  int _made = 0;
  int _codes = 0;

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
    return PlayedAnswer.json(_answerOf(trip, request), status: 201);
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
      items: [for (final trip in open.reversed) _answerOf(trip, request)],
    ),
  );

  PlayedAnswer read(PlayedRequest request) =>
      switch (_find(request.uri.pathSegments.last)) {
        final trip? => PlayedAnswer.json(_answerOf(trip, request)),
        null => request.refuse(ErrorCodes.notFound),
      };

  PlayedAnswer cancel(PlayedRequest request) {
    final CancelTripBody(:reason, :text) = CancelTripBody.fromJson(
      request.body,
    );
    final trip = _ofStep(request);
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
    if (!reason.value.startsWith('rider_')) {
      return _refuseFields(request, {'reason': _unknownValue});
    }
    if (reason == CancellationReason.riderOther) {
      final line = _clean(text);
      if (line.isEmpty || line.length > 200) {
        return _refuseFields(request, {
          'text': line.isEmpty ? _required : _outOfRange(1, 200),
        });
      }
      secrets.add(line);
    }
    _cancel(trip, TripActorKind.rider, reason);
    return const PlayedAnswer(204, []);
  }

  /// One rating for each trip, in the order of refusals of the real server.
  PlayedAnswer rate(PlayedRequest request) {
    final RateTripBody(:stars, :criteria, :comment) = RateTripBody.fromJson(
      request.body,
    );
    final line = _clean(comment);
    final marks = criteria ?? const <CriterionMark>[];
    final wrong = {
      if (stars < 1 || stars > 5) 'stars': _outOfRange(1, 5),
      if ({for (final mark in marks) mark.criterion}.length < marks.length)
        'criteria': _twice,
      if (line.length > 500) 'comment': _outOfRange(0, 500),
    };
    if (wrong.isNotEmpty) {
      return _refuseFields(request, wrong);
    }
    final trip = _ofStep(request);
    if (trip == null) {
      return request.refuse(ErrorCodes.notFound);
    }
    if (trip.state != TripState.completed) {
      return request.refuse(ErrorCodes.invalidTransition);
    }
    if (trip.rating != null) {
      return request.refuse(ErrorCodes.alreadyRated);
    }
    if (!_canBeRated(trip)) {
      return request.refuse(ErrorCodes.ratingClosed);
    }
    if (line.isNotEmpty) {
      secrets.add(line);
    }
    // No version of the trip: the real server keeps a rating beside it.
    trip._rating = RatingAnswer(
      stars: stars,
      criteria: marks,
      comment: line.isEmpty ? null : line,
    );
    return PlayedAnswer.json(_answerOf(trip, request));
  }

  bool _canBeRated(PlayedTrip trip) =>
      trip.ratingEndsAt?.isAfter(_server.now) ?? false;

  /// The trip of a step: `/trips/{id}/cancel` and its like.
  PlayedTrip? _ofStep(PlayedRequest request) => _find(
    request.uri.pathSegments.elementAt(request.uri.pathSegments.length - 2),
  );

  TripAnswer _answerOf(PlayedTrip trip, PlayedRequest request) =>
      trip.toAnswer(request.language!, canBeRated: _canBeRated(trip));

  PlayedTrip? _find(String id) =>
      all.where((trip) => trip.id == id).firstOrNull;

  /// [driver] takes the trip, who was last seen [at] a place. Each acceptance makes a new code.
  void accept(
    PlayedTrip trip, {
    PlayedDriver driver = PlayedDriver.first,
    GeoPoint? at,
  }) => _move(trip, TripState.accepted, {TripState.searching}, (moments) {
    moments.acceptedAt = _server.now;
    trip
      .._driver = driver
      .._code = _newCode()
      .._driverPlace = at == null
          ? null
          : DriverPlaceAnswer(place: at, at: _server.now);
    secrets.addAll([
      ?driver.phone,
      // As the phone app gets it, and as a person writes it.
      ?driver.phone?.replaceFirst('+963', '0'),
      driver.plate,
      if (at != null) ..._textsOf(at),
    ]);
  });

  /// The driver gives the trip back, and the search begins anew.
  void giveBack(PlayedTrip trip) => _move(
    trip,
    TripState.searching,
    {TripState.accepted, TripState.arrived},
    (moments) {
      moments
        ..searchingAt = _server.now
        ..acceptedAt = null
        ..arrivedAt = null;
      trip
        .._driver = null
        .._code = null
        .._driverPlace = null;
    },
  );

  /// The driver is at [place] since [at], or since now. The rider hears of it while the driver is followed.
  /// A place that is older than the last one goes out too, as one that was late on its way.
  void driveTo(
    PlayedTrip trip,
    GeoPoint place, {
    double? direction,
    DateTime? at,
    bool isTold = true,
  }) {
    final moment = at ?? _server.now;
    secrets.addAll(_textsOf(place));
    if (!(trip._driverPlace?.at.isAfter(moment) ?? false)) {
      trip._driverPlace = DriverPlaceAnswer(place: place, at: moment);
    }
    if (isTold && trip.isFollowed) {
      onPlace?.call(
        trip,
        DriverLocationUpdated(
          place: place,
          directionDegrees: direction,
          at: moment,
        ),
      );
    }
  }

  /// Staff give the trip a new code. The state stays, and the version grows.
  void renewCode(PlayedTrip trip) {
    trip
      .._code = _newCode()
      .._sequence += 1;
    onCode?.call(trip);
  }

  /// The server can read the code of the trip no more.
  void loseCode(PlayedTrip trip) => trip._code = null;

  /// The trip has this code, of any length.
  void setCode(PlayedTrip trip, String code) {
    trip._code = code;
    secrets.add(code);
  }

  /// Codes that stand in nothing else of a test.
  String _newCode() {
    final code = '${(4831 + 1297 * _codes++) % 9000 + 1000}';
    secrets.add(code);
    return code;
  }

  static List<String> _textsOf(GeoPoint place) => [
    '${place.lat}',
    '${place.lng}',
  ];

  void arrive(PlayedTrip trip) => _move(trip, TripState.arrived, {
    TripState.accepted,
  }, (moments) => moments.arrivedAt = _server.now);

  void start(PlayedTrip trip) => _move(trip, TripState.inProgress, {
    TripState.arrived,
  }, (moments) => moments.startedAt = _server.now);

  /// The ride ends with [fare].
  void end(PlayedTrip trip, {FinalFareAnswer fare = playedFinalFare}) =>
      _move(trip, TripState.awaitingPayment, {TripState.inProgress}, (moments) {
        moments.endedAt = _server.now;
        trip._finalFare = fare;
      });

  /// The driver received the final fare, or [received] in its place, which is no more than it.
  void complete(PlayedTrip trip, {Money? received}) =>
      _move(trip, TripState.completed, {TripState.awaitingPayment}, (moments) {
        moments.completedAt = _server.now;
        final total = trip._finalFare!.total;
        final cash = received ?? total;
        trip
          .._collectedCash = CollectedCashAnswer(
            received: cash,
            uncollected: Money(
              amount: _difference(total.amount, cash.amount),
              currency: total.currency,
            ),
          )
          .._invoiceNumber = 5300 + all.indexOf(trip) + 1
          ..ratingEndsAt = _server.now.add(ratingWindow);
      });

  static String _difference(String one, String other) {
    int hundredths(String amount) => int.parse(amount.replaceFirst('.', ''));
    final left = '${hundredths(one) - hundredths(other)}'.padLeft(3, '0');
    final end = left.length - 2;
    return '${left.substring(0, end)}.${left.substring(end)}';
  }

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

  PlayedAnswer _refuseFields(
    PlayedRequest request,
    Map<String, (String code, String arabic, String english)> wrong,
  ) => request.refuse(
    ErrorCodes.validationFailed,
    errors: {
      for (final MapEntry(key: field, value: (code, arabic, english))
          in wrong.entries)
        field: [
          ProblemField(
            code: code,
            message: request.language == 'en' ? english : arabic,
          ),
        ],
    },
  );

  static const _required = (
    'required',
    'هذا الحقل مطلوب.',
    'This field is required.',
  );

  static const _unknownValue = (
    'unknown_value',
    'القيمة غير معروفة.',
    'The value is not known.',
  );

  static const _twice = (
    'malformed',
    'لكل معيار علامة واحدة.',
    'Each criterion has one mark.',
  );

  static (String, String, String) _outOfRange(int from, int to) => (
    'out_of_range',
    'القيمة المسموحة من $from إلى $to.',
    'The value must be $from to $to.',
  );

  /// One line, as the real server keeps it.
  static String _clean(String? text) =>
      (text ?? '').split(RegExp(r'\s+')).where((word) => word != '').join(' ');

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
  PlayedDriver? _driver;
  String? _code;
  DriverPlaceAnswer? _driverPlace;
  FinalFareAnswer? _finalFare;
  CollectedCashAnswer? _collectedCash;
  int? _invoiceNumber;
  RatingAnswer? _rating;

  /// Until when the trip can be rated. Null before it is completed.
  DateTime? ratingEndsAt;

  TripState get state => _state;

  PlayedDriver? get driver => _driver;

  /// What the rider tells the driver. Null when no driver has the trip, and when the server lost it.
  String? get code => _code;

  DriverPlaceAnswer? get driverPlace => _driverPlace;

  RatingAnswer? get rating => _rating;

  int get sequence => _sequence;

  bool get isOpen => !const {
    TripState.completed,
    TripState.cancelled,
    TripState.noDriverFound,
  }.contains(_state);

  /// Whether a driver has the trip now.
  bool get isHeld => isFollowed || _state == TripState.awaitingPayment;

  /// Whether the rider may see where the driver is.
  bool get isFollowed => const {
    TripState.accepted,
    TripState.arrived,
    TripState.inProgress,
  }.contains(_state);

  /// What the rider sees of the trip in its state, as the real server decides it.
  TripAnswer toAnswer(String language, {bool canBeRated = false}) {
    final isCompleted = _state == TripState.completed;
    final driver = isHeld || isCompleted ? _driver : null;
    return TripAnswer(
      id: id,
      number: number,
      state: _state,
      sequence: _sequence,
      moments: TripMoments(
        requestedAt: _moments.requestedAt,
        searchingAt: _moments.searchingAt,
        acceptedAt: _moments.acceptedAt,
        arrivedAt: _moments.arrivedAt,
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
      vehicle: driver?.vehicleIn(language),
      driver: driver == null
          ? null
          : TripDriverAnswer(
              firstName: driver.firstName,
              averageRating: isHeld ? driver.average : null,
              phone: isHeld ? driver.phone : null,
            ),
      code: const {TripState.accepted, TripState.arrived}.contains(_state)
          ? _code
          : null,
      driverPlace: isFollowed ? _driverPlace : null,
      finalFare: _finalFare,
      collectedCash: _collectedCash,
      invoiceNumber: _invoiceNumber,
      rating: _rating,
      ratingOpenUntil: isCompleted && _rating == null && canBeRated
          ? ratingEndsAt
          : null,
      cancellation: _cancellation,
    );
  }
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
