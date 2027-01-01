import 'dart:convert';

import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_core/testing.dart';
import 'package:taxi_rider/state/driver_place.dart';
import 'package:taxi_rider/state/driver_way.dart';
import 'package:taxi_rider/state/open_trip.dart';
import 'package:taxi_rider/state/trip_estimate.dart';
import 'package:taxi_rider/state/trip_points.dart';
import 'package:taxi_rider/state/trip_request.dart';
import 'package:taxi_ui/taxi_ui.dart';

// What the trials of the rider app share.

/// What the screens of the rider app do with its state, without the screens.
final class RiderOfTrial {
  RiderOfTrial(TaxiCore core)
    : _container = ProviderContainer(
        overrides: [coreProvider.overrideWithValue(core)],
        retry: (_, _) => null,
      ) {
    addTearDown(_container.dispose);
    _container
      ..listen(openTripProvider, (_, _) {})
      ..listen(tripPointsProvider, (_, _) {})
      ..listen(tripEstimateProvider, (_, _) {})
      ..listen(tripRequestProvider, (_, _) {})
      // What the place of a trip with a driver watches.
      ..listen(driverPlaceProvider, (_, _) {})
      ..listen(wayMemoryProvider, (_, _) {})
      ..listen(driverWayProvider, (_, _) {});
  }

  static const _typeOfTrial = 'رحلة تجريبية';

  final ProviderContainer _container;

  TripPointsKeeper get points => _container.read(tripPointsProvider.notifier);

  TripPoints get pointsNow => _container.read(tripPointsProvider);

  TripAnswer? get trip => _container.read(openTripProvider).trip;

  TripRequest get requestNow => _container.read(tripRequestProvider);

  TripEstimateKeeper get _estimates =>
      _container.read(tripEstimateProvider.notifier);

  /// Asks until there is a fare of the service type of the trial, and selects it. An environment has
  /// others too.
  Future<void> estimateOfTrial() async {
    for (var tries = 0; ; tries++) {
      await until(
        () => _container.read(tripEstimateProvider) is! EstimateAwaited,
      );
      if (_container.read(tripEstimateProvider) case EstimateShown(
        :final answer,
      )) {
        if (answer.items.where((type) => type.name == _typeOfTrial).firstOrNull
            case final type?) {
          _estimates.select(type);
          return;
        }
      }
      if (tries == 18) {
        fail('The service type of the trial has no estimate');
      }
      await Future<void>.delayed(const Duration(seconds: 5));
      _estimates.askAgain();
    }
  }

  Future<bool> request() =>
      _container.read(tripRequestProvider.notifier).send();

  Future<bool> cancel(CancellationReason reason) =>
      _container.read(openTripProvider.notifier).cancel(reason);

  Future<void> rate(RateTripBody rating) =>
      _container.read(openTripProvider.notifier).rate(rating);

  DriverPlace? get driverPlace => _container.read(driverPlaceProvider);

  DriverWay? get driverWay => _container.read(driverWayProvider);

  void requestAgain() => requestTripAgain(_container.read, trip!);
}

Future<TaxiCore> coreOfTrial(
  AppKind app,
  Set<String> tokens,
  LossyConnection? connection,
) async {
  final secure = MemorySecureStore();
  secure.onWrite = (_, _) {
    if (secure.values[SecretKey.tokens] case final kept?) {
      final read = SessionTokens.fromJson(jsonDecode(kept));
      tokens.addAll([read.accessToken, read.refreshToken]);
    }
  };
  final core = TaxiCore(
    app: app,
    version: const AppVersion(1, 0, 0),
    address: ServerAddress.read(LiveServer.url, isDebug: true),
    secure: secure,
    plain: MemoryPlainStore(),
    adapter: connection,
  );
  await core.load();
  addTearDown(core.close);
  core.comeToFront();
  return core;
}

Future<void> signIn(TaxiCore core, PhoneNumber phone) async {
  await core.account.requestCode(phone);
  await core.account.verifyCode(phone, await LiveServer.codeFor(phone));
}

Future<void> sendPlace(TaxiCore driver, GeoPoint place) async {
  final now = DateTime.now().toUtc();
  final received = await driver.client.sendLocations(
    LocationBatchBody(
      sentAt: now,
      points: [
        LocationPointBody(
          measuredAt: now,
          place: place,
          accuracyMetres: 8,
          isMock: false,
        ),
      ],
    ),
  );
  expect((received.newPoints, received.refusedPoints), (1, 0));
}

PhoneNumber phoneOfTrial(String typed) => PhoneNumber.tryParse(
  LiveServer.number(typed),
  prefix: Settings.phonePrefix.fallback,
)!;

/// Asks the server once a second until it is true.
Future<void> untilTrue(Future<bool> Function() ask) async {
  final time = Stopwatch()..start();
  while (!await ask()) {
    if (time.elapsed > const Duration(seconds: 40)) {
      fail('It did not happen within ${time.elapsed.inSeconds} seconds');
    }
    await Future<void>.delayed(const Duration(seconds: 1));
  }
}

Future<Refusal> refusalOf(Future<Object?> asking) async {
  try {
    await asking;
  } on Refusal catch (refusal) {
    return refusal;
  }
  fail('The server did not refuse');
}

/// Whether a code stands somewhere in these lines. It has so few digits that they also stand in a moment or in a
/// duration, so only a word of its own counts.
bool hasCode(String lines, String code) =>
    RegExp('(?<![\\w:.+-])$code(?![\\w:-]|\\.\\d| ms)').hasMatch(lines);
