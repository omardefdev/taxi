import 'dart:async';
import 'dart:math';

import 'package:flutter/foundation.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_driver_location/src/batch_sender.dart';
import 'package:taxi_driver_location/src/location_point.dart';
import 'package:taxi_driver_location/src/location_source.dart';
import 'package:taxi_driver_location/src/point_queue.dart';
import 'package:taxi_driver_location/src/point_store.dart';
import 'package:taxi_driver_location/src/recording.dart';
import 'package:taxi_driver_location/src/sending_status.dart';

/// The sending of the location: while it is on, the app records points and brings them to the server,
/// also while it is hidden (PLAN-09). A screen switches it, sets its mode and shows its [status].
///
/// It follows the core: the session, the required update, and whether the app is in front. The core
/// has read its stores before this begins.
final class LocationSending {
  LocationSending({
    required this._core,
    required this._source,
    required this._store,
    required this._notice,
  }) {
    _queue = PointQueue(
      _store,
      onDropped: (count) =>
          _change((now) => now.copyWith(dropped: now.dropped + count)),
    );
    _sender = BatchSender(
      _core.client,
      _queue,
      onSent: (count) {
        _change((now) => now.copyWith(sent: now.sent + count));
        unawaited(_recount());
      },
      onRefused: () => _change((now) => now.copyWith(refused: now.refused + 1)),
    );
    _core.session.addListener(_followSession);
    _core.settings.addListener(_follow);
    _core.isInFront.addListener(_follow);
    _core.language.addListener(_changeNotice);
    _core.account.beforeSignOut = _leave;
    _switches = _source.switches.listen((_) => _follow());
    _followSession();
  }

  /// How long a sign-out waits for the last batch.
  static const lastTry = Duration(seconds: 5);

  /// After this silence in front the app asks the phone anew, and then after longer and longer ones.
  /// The first request after the start of the program can be lost, and a request can die with a
  /// location that was switched off. Both are counted in the paces of the request.
  static const firstPatience = 2;
  static const longestPatience = 12;

  static const _yes = 'yes';
  static const _no = 'no';

  final TaxiCore _core;
  final LocationSource _source;
  final PointStore _store;

  /// The texts of the notification in the language of the app at this moment.
  final LocationNotice Function() _notice;

  late final PointQueue _queue;
  late final BatchSender _sender;
  late final StreamSubscription<void> _switches;
  final _status = ValueNotifier(const SendingStatus());

  /// What holds from the start of the sending to its end. The recording is null while it is off.
  Recording? _recording;
  Duration _pace = Duration.zero;
  int _mostPoints = Settings.batchPoints.fallback;

  /// The one request to the phone.
  StreamSubscription<LocationPoint>? _request;

  /// Why the request has to be made anew as soon as the app is in front: nothing comes from it, or its
  /// notification has the language of before.
  bool _isSilent = false;
  bool _isOutdated = false;
  int _patience = firstPatience;
  Timer? _silence;

  /// The last point on its way into the queue.
  Future<void> _keeping = Future.value();

  /// The queue may hold points of a session that has ended.
  bool _mustEmpty = false;
  bool _isLoaded = false;
  bool _isLeaving = false;
  bool _isClosed = false;

  bool _isFollowing = false;
  bool _hasChanged = false;
  Future<void> _followed = Future.value();

  ValueListenable<SendingStatus> get status => _status;

  /// Lets the phone ask for the location when a permission is missing, and returns whether the app
  /// has it then. A screen says before in its own words what happens with the location.
  Future<bool> askPermission() async {
    if (await _hasPermission) {
      return true;
    }
    await _source.askPermission();
    await _follow();
    return _hasPermission;
  }

  Future<bool> get _hasPermission async => switch (await _source.check()) {
    LocationBlock.permissionMissing || LocationBlock.onlyApproximate => false,
    LocationBlock.switchedOff || null => true,
  };

  /// From now on the sending should be on. It begins at once when nothing stands in the way, and
  /// otherwise as soon as it can.
  Future<void> switchOn() => _wish(true);

  /// The recording ends at once. What waits is tried once more, and then it waits for the next start.
  Future<void> switchOff() async {
    await _wish(false);
    await _sendRest();
  }

  /// Changes the pace of the recording. The request to the phone goes on.
  Future<void> setMode(SendingMode mode) async {
    await _follow();
    _change((now) => now.copyWith(mode: mode));
    await _write(StoredWord.mode, mode.name);
  }

  /// Opens the settings of the phone where the block ends.
  Future<void> openSettings() async {
    if (_status.value.state case SendingBlocked(:final reason)) {
      await _source.openSettings(reason);
    }
  }

  void close() {
    _isClosed = true;
    // The pass that runs now ends at its next step.
    _hasChanged = true;
    _core.session.removeListener(_followSession);
    _core.settings.removeListener(_follow);
    _core.isInFront.removeListener(_follow);
    _core.language.removeListener(_changeNotice);
    _core.account.beforeSignOut = null;
    _sender.stop();
    _silence?.cancel();
    unawaited(_switches.cancel());
    unawaited(_request?.cancel());
    unawaited(_followed.then((_) => _keeping).then((_) => _store.close()));
    _status.dispose();
  }

  // --- What the sending follows ----------------------------------------------------------------------

  void _followSession() {
    if (_core.session.value is! OpenSession) {
      // At once, so that no point of this session can go out with the token of the next one.
      _sender.stop();
      _mustEmpty = true;
      _isLeaving = false;
    }
    _follow();
  }

  /// Something has changed. One pass after the other brings the sending to where it should be, and
  /// the result is the end of the last one.
  Future<void> _follow() {
    _hasChanged = true;
    if (!_isFollowing) {
      _isFollowing = true;
      _followed = _followAll();
    }
    return _followed;
  }

  Future<void> _followAll() async {
    while (_hasChanged && !_isClosed) {
      _hasChanged = false;
      try {
        await _settle();
      } on Exception {
        // Without the queue nothing is recorded and nothing is sent. The next change tries again.
        AppLog.event(AppEvent.locationQueueFailed);
        await _endRequest();
      }
    }
    _isFollowing = false;
  }

  /// One pass. It ends early when something has changed again, because the next one begins then.
  Future<void> _settle() async {
    if (_mustEmpty) {
      await _empty();
    } else if (!_isLoaded) {
      await _load();
    }
    if (_hasChanged) {
      return;
    }
    if (!_shouldRun) {
      await _rest();
      return;
    }
    _prepare();
    _sender.start(mostPoints: _mostPoints);

    final block = await _source.check();
    if (_hasChanged) {
      return;
    }
    if (block != null) {
      if (block != LocationBlock.switchedOff) {
        // Without its permission the request is dead. With a location that is switched off it may
        // live again, and Android would not allow a new one while the app is hidden.
        await _endRequest();
      }
      _setState(SendingBlocked(block));
      return;
    }
    final isRunning =
        _request != null &&
        !_isSilent &&
        !_isOutdated &&
        _status.value.state is SendingOn;
    if (isRunning || !_core.isInFront.value) {
      return;
    }
    await _endRequest();
    // Android refuses the service while the app is hidden, and after such a refusal the package never
    // brings it to the foreground again. So this is asked right before the start.
    if (!_hasChanged && _core.isInFront.value) {
      _begin();
    }
  }

  bool get _shouldRun =>
      _status.value.isWanted &&
      !_isLeaving &&
      !_core.settings.value.isUpdateNeeded &&
      switch (_core.session.value) {
        OpenSession(:final isRegistering) => !isRegistering,
        _ => false,
      };

  /// The sending is off. What waits stays, as long as it is not too old.
  Future<void> _rest() async {
    await _endRequest();
    _recording = null;
    if (!_sender.isInLastTry) {
      _sender.stop();
    }
    _setState(const SendingOff());
    _queue.longest = _timeInQueue;
    await _queue.dropOld();
    await _recount();
  }

  /// Reads the settings. They hold until the sending ends.
  void _prepare() {
    if (_recording == null) {
      final settings = _core.settings.value;
      final paces = Paces(settings);
      _recording = Recording(paces);
      _pace = paces.ofRequest;
      _mostPoints = settings.of(Settings.batchPoints);
      _queue.longest = _timeInQueue;
      _patience = firstPatience;
    }
  }

  Duration get _timeInQueue =>
      Duration(hours: _core.settings.value.of(Settings.queueHours));

  // --- The queue and its session ---------------------------------------------------------------------

  /// A new session begins with an empty queue, without a wish and in the first mode.
  Future<void> _empty() async {
    _mustEmpty = false;
    try {
      await _endRequest();
      _recording = null;
      await _keeping;
      await _store.clear();
    } on Object {
      _mustEmpty = true;
      rethrow;
    }
    _isLoaded = true;
    _setState(const SendingOff());
    _change((_) => const SendingStatus());
  }

  Future<void> _load() async {
    final wish = await _store.read(StoredWord.wish);
    final mode = await _store.read(StoredWord.mode);
    _isLoaded = true;
    _change(
      (now) => now.copyWith(
        isWanted: wish == _yes,
        mode: SendingMode.values.asNameMap()[mode],
      ),
    );
    await _recount();
  }

  Future<void> _wish(bool isWanted) async {
    // First the queue of an earlier session goes, because its words go with it.
    await _follow();
    if (_core.session.value is! OpenSession) {
      // A wish belongs to its session, and the next one begins without it.
      return;
    }
    _change((now) => now.copyWith(isWanted: isWanted));
    await _write(StoredWord.wish, isWanted ? _yes : _no);
    await _follow();
  }

  Future<void> _write(StoredWord word, String value) async {
    if (_mustEmpty) {
      return;
    }
    try {
      await _store.write(word, value);
    } on Exception {
      AppLog.event(AppEvent.locationQueueFailed);
    }
  }

  /// The person signs out. The tokens are still there, so what waits can go once more. The end of the
  /// session deletes the rest.
  Future<void> _leave() async {
    _isLeaving = true;
    await _follow();
    await _sendRest();
  }

  Future<void> _sendRest() async {
    await _keeping;
    // The person may have switched it on again in the meantime.
    if (!_shouldRun &&
        _core.session.value is OpenSession &&
        !_core.settings.value.isUpdateNeeded) {
      await _sender.stopAfterLastTry(lastTry, mostPoints: _mostPoints);
    }
  }

  // --- The request to the phone ----------------------------------------------------------------------

  void _begin() {
    _isSilent = false;
    _isOutdated = false;
    _request = _source
        .measure(pace: _pace, notice: _notice())
        // An error says that something stands in the way, and the next pass looks what it is. The
        // request may go on by itself afterwards, so it is not ended here.
        .listen(_measured, onError: (_) => _follow());
    _core.worksInBackground = true;
    _setState(const SendingOn());
    _expectWithin(_patience);
    _patience = min(_patience * 2, longestPatience);
  }

  Future<void> _endRequest() async {
    _silence?.cancel();
    final request = _request;
    _request = null;
    if (request != null && !_isClosed) {
      _core.worksInBackground = false;
      await request.cancel();
    }
  }

  /// When nothing comes within so many [paces], the request is made anew. That needs an app in front,
  /// so a hidden one does it when it comes back.
  void _expectWithin(int paces) {
    _silence?.cancel();
    _silence = Timer(_pace * paces, () {
      _isSilent = true;
      _follow();
    });
  }

  /// Android shows the texts of the notification as they were at the start of the request.
  void _changeNotice() {
    _isOutdated = true;
    _follow();
  }

  void _measured(LocationPoint point) {
    _isSilent = false;
    _patience = firstPatience;
    _expectWithin(longestPatience);
    // The location may have come back while the app was hidden.
    _setState(const SendingOn());
    if (_recording!.takes(point, _status.value.mode)) {
      _keeping = _keep(point);
    }
  }

  Future<void> _keep(LocationPoint point) async {
    try {
      await _queue.add(point);
    } on Exception {
      AppLog.event(AppEvent.locationQueueFailed);
      return;
    }
    _change((now) => now.copyWith(recorded: now.recorded + 1));
    _sender.hasNews();
    await _recount();
  }

  // --- What a screen shows ---------------------------------------------------------------------------

  Future<void> _recount() async {
    try {
      final waiting = await _queue.count();
      _change((now) => now.copyWith(waiting: waiting));
    } on Exception {
      AppLog.event(AppEvent.locationQueueFailed);
    }
  }

  void _setState(SendingState state) {
    final isSame = switch ((_status.value.state, state)) {
      (SendingBlocked(reason: final before), SendingBlocked(:final reason)) =>
        before == reason,
      (final before, _) => before.runtimeType == state.runtimeType,
    };
    if (!isSame) {
      AppLog.event(switch (state) {
        SendingOff() => AppEvent.locationSendingOff,
        SendingOn() => AppEvent.locationSendingOn,
        SendingBlocked() => AppEvent.locationSendingBlocked,
      });
      _change((now) => now.copyWith(state: state));
    }
  }

  void _change(SendingStatus Function(SendingStatus now) change) {
    if (!_isClosed) {
      _status.value = change(_status.value);
    }
  }
}
