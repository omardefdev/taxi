import 'dart:async';

import 'package:clock/clock.dart';
import 'package:taxi_driver_location/src/location_point.dart';
import 'package:taxi_driver_location/src/location_source.dart';

/// The location of a phone that the test plays. It behaves as the first try of PLAN-09 found it on
/// Android.
final class PlayedLocationSource implements LocationSource {
  PlayedLocationSource({this.isInFront});

  /// Whether the played app is in front. A start of the service while it is hidden fails the test,
  /// because Android refuses it.
  bool Function()? isInFront;

  /// What stands in the way. The test changes it with [switchLocation] and with the answer to the
  /// question.
  LocationBlock? block;

  /// What the person answers to the question of the phone. Null is a yes to the precise location.
  LocationBlock? answer;

  /// How often the phone asked the person.
  int questions = 0;

  /// The blocks whose settings were opened.
  final List<LocationBlock> openedSettings = [];

  /// Every request to the phone, in its order.
  final List<PlayedRequestForLocation> requests = [];

  /// Whether the requests live again by themselves when the location is switched on, as with Google
  /// Play services. With the location manager of Android they are dead.
  bool comesBack = true;

  /// Whether the next request is lost, as the first one after the start of the program can be.
  bool losesNext = false;

  /// Where the vehicle is, and how fast. The test may change it at any moment.
  double latitude = 33.513807;
  double longitude = 36.276528;
  double? speed = 10;
  double? accuracy = 6.4;
  bool isMock = false;

  final _switches = StreamController<void>.broadcast();

  /// The request that runs now.
  PlayedRequestForLocation? get running =>
      requests.isEmpty || requests.last.isOver ? null : requests.last;

  @override
  Stream<void> get switches => _switches.stream;

  @override
  Future<LocationBlock?> check() async => block;

  @override
  Future<void> askPermission() async {
    questions++;
    block = answer;
  }

  @override
  Future<void> openSettings(LocationBlock block) async =>
      openedSettings.add(block);

  @override
  Stream<LocationPoint> measure({
    required Duration pace,
    required LocationNotice notice,
  }) {
    if (!(isInFront?.call() ?? true)) {
      throw StateError('Android refuses the service while the app is hidden');
    }
    final request = PlayedRequestForLocation(
      pace,
      notice,
      at: clock.now(),
      isLost: losesNext,
    );
    losesNext = false;
    requests.add(request);
    return request._points.stream;
  }

  /// The phone measured the place where the vehicle is now, or the values that a test gives.
  void measureNow({DateTime? at}) {
    final point = LocationPoint.measured(
      at: at ?? clock.now(),
      latitude: latitude,
      longitude: longitude,
      accuracy: accuracy,
      speed: speed,
      direction: 90,
      isMock: isMock,
    );
    final request = running;
    if (request != null && !request.isLost && block == null && point != null) {
      request.delivered++;
      request._points.add(point);
    }
  }

  /// Somebody switches the location of the whole phone.
  void switchLocation({required bool isOn}) {
    block = isOn ? null : LocationBlock.switchedOff;
    if (!isOn) {
      running?._points.addError(StateError('The location is switched off'));
      running?.isLost |= !comesBack;
    }
    _switches.add(null);
  }
}

/// One request to the played phone.
final class PlayedRequestForLocation {
  PlayedRequestForLocation(
    this.pace,
    this.notice, {
    required this.at,
    required this.isLost,
  }) {
    // A phone answers later, and so does this.
    _points.onCancel = () async => isOver = true;
  }

  final Duration pace;
  final LocationNotice notice;
  final DateTime at;

  /// Whether nothing comes from it.
  bool isLost;
  bool isOver = false;

  /// How many locations it has brought.
  int delivered = 0;

  // The test moves the time, so a location arrives in the moment in which it was measured.
  final _points = StreamController<LocationPoint>(sync: true);
}
