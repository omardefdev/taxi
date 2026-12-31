import 'dart:async';

import 'package:clock/clock.dart';
import 'package:flutter/widgets.dart';
import 'package:taxi_own_location/src/own_location_source.dart';
import 'package:taxi_own_location/src/own_location_state.dart';

/// The own location, «موقعي»: where the phone of the rider is now (PLAN-23 section 3.7).
///
/// It asks the phone for a location only while somebody listens to [states] and the app is not hidden, and
/// it asks the person only when a screen calls [ask]. The last state stays in the memory for the next
/// screen. Nothing is stored, and nothing goes into the log.
final class OwnLocation {
  OwnLocation(this._source) {
    _life = AppLifecycleListener(
      // Not when the app only loses the focus, for example to the question of the phone.
      onHide: () {
        _isHidden = true;
        _follow();
      },
      // Also after the question of the phone, which can end without an answer, and after its settings.
      onResume: () {
        _isHidden = false;
        _follow();
        unawaited(_look());
      },
    );
  }

  /// A location that is older says where the person was.
  static const freshFor = Duration(minutes: 2);

  /// So long the member waits after a request that failed, before it makes another one.
  static const pauseAfterFailure = Duration(seconds: 10);

  final OwnLocationSource _source;
  late final AppLifecycleListener _life;

  late final StreamController<OwnLocationState> _states =
      StreamController.broadcast(onListen: _begin, onCancel: _follow);
  OwnLocationState _state = const OwnLocationUnknown();
  DateTime? _foundAt;

  StreamSubscription<void>? _switches;
  StreamSubscription<OwnLocationFound>? _locations;
  Timer? _pause;

  /// The phone said that it asks no more. Android says it only as the answer to a question.
  bool _isRefusedForGood = false;

  /// Only the newest look at the phone counts.
  int _looks = 0;
  bool _isHidden = false;
  bool _isClosed = false;

  /// What holds now. While nobody listens it is what held before.
  OwnLocationState get state => _state;

  /// Each change, from the next one on.
  Stream<OwnLocationState> get states => _states.stream;

  bool get _isWanted => !_isClosed && !_isHidden && _states.hasListener;

  /// Lets the phone ask the person for the location. A screen says before what it is for. The answer is
  /// among the [states], and it may never come.
  Future<void> ask() async {
    final block = await _source.ask();
    _isRefusedForGood = block == OwnLocationBlock.refusedForGood;
    await _look();
  }

  /// Opens the settings of the phone in which the block of now ends.
  Future<void> openSettings() async {
    switch (_state) {
      case OwnLocationRefused():
        await _source.openSettings(OwnLocationBlock.refusedForGood);
      case OwnLocationSwitchedOff():
        await _source.openSettings(OwnLocationBlock.switchedOff);
      case _:
        return;
    }
  }

  Future<void> close() async {
    _isClosed = true;
    _life.dispose();
    _follow();
    await _states.close();
  }

  void _begin() {
    _follow();
    unawaited(_look());
  }

  /// Hears of the phone as long as somebody wants it, and lets it go then.
  void _follow() {
    if (_isWanted) {
      _switches ??= _source.switches.listen((_) => unawaited(_look()));
      return;
    }
    _looks++;
    unawaited(_switches?.cancel());
    _switches = null;
    _stop();
  }

  void _stop() {
    _pause?.cancel();
    unawaited(_locations?.cancel());
    _locations = null;
  }

  /// Looks what stands in the way, and listens to the phone when nothing does.
  Future<void> _look({bool hasFailed = false}) async {
    if (!_isWanted) {
      return;
    }
    final look = ++_looks;
    final block = await _source.check();
    if (look != _looks) {
      return;
    }
    if (block == null) {
      _isRefusedForGood = false;
      _listen(hasFailed: hasFailed);
      return;
    }
    _stop();
    _show(switch (block) {
      OwnLocationBlock.switchedOff => const OwnLocationSwitchedOff(),
      OwnLocationBlock.notAllowed when !_isRefusedForGood =>
        const OwnLocationNotAllowed(),
      _ => const OwnLocationRefused(),
    });
  }

  void _listen({required bool hasFailed}) {
    final isFresh =
        _state is OwnLocationFound &&
        clock.now().difference(_foundAt!) <= freshFor;
    if (!isFresh) {
      _show(const OwnLocationAwaited());
    }
    if (hasFailed) {
      _pause = Timer(pauseAfterFailure, _look);
      return;
    }
    _pause?.cancel();
    _locations ??= _source.locations.listen(
      (found) {
        _foundAt = clock.now();
        _show(found);
      },
      // The request may be dead. The phone says what stands in the way, and when nothing does, a new
      // request follows after a while.
      onError: (_) {
        _stop();
        unawaited(_look(hasFailed: true));
      },
    );
  }

  void _show(OwnLocationState state) {
    if (_state.runtimeType != state.runtimeType || state is OwnLocationFound) {
      _state = state;
      _states.add(state);
    }
  }
}
