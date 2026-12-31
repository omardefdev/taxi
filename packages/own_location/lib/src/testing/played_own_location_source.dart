import 'dart:async';

import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_own_location/src/own_location_source.dart';
import 'package:taxi_own_location/src/own_location_state.dart';

/// The location of a phone that the test plays, as the package tells it on Android: only the answer to a
/// question says that the phone asks no more.
final class PlayedOwnLocationSource implements OwnLocationSource {
  PlayedOwnLocationSource({this.block = OwnLocationBlock.notAllowed});

  /// What stands in the way. The test changes it with [answer] and with [switchLocation].
  OwnLocationBlock? block;

  /// How often the phone asked the person.
  int questions = 0;

  /// How often the app looked what stands in the way.
  int looks = 0;

  /// The blocks whose settings were opened.
  final List<OwnLocationBlock> openedSettings = [];

  /// How often the app began to listen to the locations.
  int requests = 0;

  Completer<OwnLocationBlock?>? _question;
  StreamController<OwnLocationFound>? _running;
  final _switches = StreamController<void>.broadcast();

  /// Whether the app listens to the locations now.
  bool get isRunning => _running != null;

  /// Whether the app hears of the switch of the phone now.
  bool get isHeard => _switches.hasListener;

  @override
  Future<OwnLocationBlock?> check() async {
    looks++;
    return block == OwnLocationBlock.refusedForGood
        ? OwnLocationBlock.notAllowed
        : block;
  }

  @override
  Future<OwnLocationBlock?> ask() {
    questions++;
    return (_question = Completer()).future;
  }

  /// The person answers the question of the phone. Null is a yes.
  void answer(OwnLocationBlock? answer) {
    block = answer;
    _question!.complete(answer);
    _question = null;
  }

  @override
  Future<void> openSettings(OwnLocationBlock block) async =>
      openedSettings.add(block);

  @override
  Stream<void> get switches => _switches.stream;

  @override
  Stream<OwnLocationFound> get locations {
    final running = StreamController<OwnLocationFound>();
    return (running
          ..onListen = () {
            requests++;
            _running = running;
          }
          ..onCancel = () => _running = null)
        .stream;
  }

  /// The phone measured where it is. Nobody hears it while [isRunning] is false.
  void find(double lat, double lng, {double? accuracyMetres = 8}) =>
      _running?.add(
        OwnLocationFound(
          GeoPoint(lat: lat, lng: lng),
          accuracyMetres: accuracyMetres,
        ),
      );

  /// The request of the app ends with an error.
  void fail() => _running?.addError(StateError('The request failed'));

  /// Somebody switches the location of the whole phone.
  void switchLocation({required bool isOn}) {
    block = isOn ? null : OwnLocationBlock.switchedOff;
    _switches.add(null);
  }
}
