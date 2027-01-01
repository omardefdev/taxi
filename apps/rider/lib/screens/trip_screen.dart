import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:material_ui/material_ui.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_maps/taxi_maps.dart';
import 'package:taxi_rider/components/map_with_sheet.dart';
import 'package:taxi_rider/components/question.dart';
import 'package:taxi_rider/components/trip_words.dart';
import 'package:taxi_rider/state/chosen_place.dart';
import 'package:taxi_rider/state/open_trip.dart';
import 'package:taxi_rider/state/trip_request.dart';
import 'package:taxi_ui/taxi_ui.dart';

/// The place of the trip that the app follows. What it shows follows the state of the trip: the wait for a
/// driver (S-R-08) with its end, and until PLAN-25 a few words about the rest (PLAN-24 sections 3.10 to 3.13).
class TripScreen extends ConsumerStatefulWidget {
  const TripScreen({super.key});

  @override
  ConsumerState<TripScreen> createState() => _TripScreenState();
}

class _TripScreenState extends ConsumerState<TripScreen> with Sending {
  static const _near = 16.0;

  final _map = TaxiMapController();

  /// The trip stays on the screen while the screen goes away.
  TripAnswer? _trip;
  List<GeoPoint> _line = const [];

  /// The view of the whole trip, until the rider moves the map.
  MapView? _whole;

  @override
  void initState() {
    super.initState();
    _take(ref.read(openTripProvider).trip);
    if (_trip == null) {
      // Nothing to show here.
      WidgetsBinding.instance.addPostFrameCallback((_) => _goHome());
    }
  }

  @override
  void dispose() {
    _map.dispose();
    super.dispose();
  }

  void _take(TripAnswer? trip) {
    if (trip != null && trip.id != _trip?.id) {
      _line = readRouteLine(trip.plannedRoute.line) ?? const [];
      _whole = MapView.whole([trip.pickup, ..._line, trip.dropoff]);
    }
    _trip = trip ?? _trip;
  }

  void _goHome() {
    if (mounted) {
      context.go(Places.home);
    }
  }

  void _showWhole() {
    if (_whole case final whole?) {
      _map.show(whole);
    }
  }

  void _onRest(GeoPoint place) {
    if (_whole case final whole?
        when !isSamePoint(whole.cameraFor(Size.zero).place, place)) {
      _whole = null;
    }
  }

  OpenTripFollower get _follower => ref.read(openTripProvider.notifier);

  /// The rider has seen the end of a trip that has ended. Any other one goes on.
  void _leave() => ref.read(openTripProvider).hasEnded
      ? _follower.letGo()
      : Navigator.of(context).pop();

  Future<void> _cancel() async {
    final texts = Texts.of(context);
    final isSure = await ask(
      context,
      title: texts.cancelRequest,
      text: texts.cancelRequestText,
      yes: texts.cancelRequest,
      no: texts.keepSearching,
    );
    // A driver may have taken the trip in the meantime.
    if (isSure && mounted) {
      await _sendCancellation();
    }
  }

  Future<void> _sendCancellation() async {
    if (ref.read(openTripProvider).trip?.isSearching ?? false) {
      await send(_follower.cancel);
    }
  }

  @override
  Widget build(BuildContext context) {
    final texts = Texts.of(context);
    forgetFailureWithLanguage();
    ref.listen(openTripProvider, (_, now) {
      if (now.isThere) {
        setState(() => _take(now.trip));
      } else {
        _goHome();
      }
    });
    final reading = ref.watch(openTripProvider.select((now) => now.failure));
    final isLate = ref.watch(isChannelLateProvider);
    final trip = _trip;
    if (trip == null) {
      return Scaffold(
        body: Center(
          child: CircularProgressIndicator(semanticsLabel: texts.loading),
        ),
      );
    }
    final cancelling = trip.isSearching ? failure : null;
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
          opening: _whole,
          hasPin: false,
          onRest: _onRest,
          onCovered: _showWhole,
          onOwnLocation: (found) {
            _whole = null;
            _map.show(MapView.place(found.place, zoom: _near));
          },
          line: _line,
          markers: [
            MapMarker(
              id: MarkerKind.start.name,
              place: trip.pickup,
              kind: MarkerKind.start,
            ),
            MapMarker(
              id: MarkerKind.end.name,
              place: trip.dropoff,
              kind: MarkerKind.end,
            ),
          ],
          buttons: [
            MapButton(
              icon: Icons.arrow_back,
              label: MaterialLocalizations.of(context).backButtonTooltip,
              onPressed: _leave,
            ),
          ],
          topic: (trip.state, cancelling, reading, isLate),
          sheet: [
            if (cancelling != null)
              FailureNotice(cancelling, onTryAgain: _sendCancellation)
            // The app reads again by itself, so there is no button for it.
            else if (reading is NoAnswer || reading == null && isLate)
              Notice(
                title: reading == null
                    ? texts.connectionLost
                    : texts.noConnection,
                text: texts.reconnecting,
                icon: Icons.sync_problem,
              )
            else if (reading != null)
              FailureNotice(reading),
            if (trip.isSearching) ...[
              _Search(trip),
              TripFacts(trip, hasPayment: true),
            ] else ...[
              _Title(stateText(texts, trip)),
              if (trip.state == TripState.noDriverFound)
                Text(texts.noDriverFoundText)
              else if (!trip.hasEnded)
                TripFacts(trip),
            ],
          ],
          footer: [
            if (trip.isSearching)
              OutlinedButton(
                onPressed: isSending ? null : _cancel,
                child: Text(texts.cancelRequest),
              )
            else if (trip.state == TripState.noDriverFound) ...[
              MainButton(
                label: texts.requestAgain,
                onPressed: () => requestTripAgain(ref.read, trip),
              ),
              TextButton(onPressed: _leave, child: Text(texts.backToMap)),
            ] else if (trip.hasEnded)
              MainButton(label: texts.backToMap, onPressed: _leave),
          ],
        ),
      ),
    );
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
