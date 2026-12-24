import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:material_ui/material_ui.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_maps/src/map_marker.dart';
import 'package:taxi_maps/src/map_view.dart';
import 'package:taxi_maps/src/route_line.dart';
import 'package:taxi_maps/src/taxi_map.dart';
import 'package:taxi_ui/taxi_ui.dart';

/// The map with a pin, and a route between two places that the pin sets (PLAN-12 section 3.7). It is
/// there to try the map on a phone, until PLAN-23 and PLAN-27 bring the real screens.
class MapScreen extends ConsumerStatefulWidget {
  const MapScreen({super.key});

  @override
  ConsumerState<MapScreen> createState() => _MapScreenState();
}

class _MapScreenState extends ConsumerState<MapScreen> with Sending {
  final _map = TaxiMapController();

  /// The place under the pin. Null until the map tells one.
  GeoPoint? _pin;
  GeoPoint? _start;
  GeoPoint? _end;
  RouteFound? _route;
  List<GeoPoint> _line = const [];

  @override
  void dispose() {
    _map.dispose();
    super.dispose();
  }

  /// Another start or another end needs another route.
  void _set({GeoPoint? start, GeoPoint? end}) {
    setState(() {
      _start = start;
      _end = end;
      _route = null;
      _line = const [];
      failure = null;
    });
    _findRoute().ignore();
  }

  Future<void> _findRoute() async {
    final (start, end) = (_start, _end);
    if (start == null || end == null) {
      return;
    }
    await send(() async {
      final route = await ref
          .read(coreProvider)
          .client
          .findRoute(
            fromLat: start.lat,
            fromLng: start.lng,
            toLat: end.lat,
            toLng: end.lng,
          );
      if (mounted) {
        setState(() {
          _route = route;
          _line = readRouteLine(route.line) ?? const [];
        });
        _map.show(MapView.whole([start, ..._line, end]));
      }
    });
  }

  @override
  Widget build(BuildContext context) {
    forgetFailureWithLanguage();
    final texts = Texts.of(context);
    return Scaffold(
      appBar: AppBar(title: Text(texts.map), actions: const [LanguageSwitch()]),
      body: SafeArea(
        child: LayoutBuilder(
          builder: (context, limits) => Column(
            crossAxisAlignment: CrossAxisAlignment.stretch,
            children: [
              Expanded(
                child: TaxiMap(
                  controller: _map,
                  hasPin: true,
                  onRest: (place) => setState(() => _pin = place),
                  line: _line,
                  markers: [
                    if (_start case final place?)
                      MapMarker(
                        id: MarkerKind.start.name,
                        place: place,
                        kind: MarkerKind.start,
                      ),
                    if (_end case final place?)
                      MapMarker(
                        id: MarkerKind.end.name,
                        place: place,
                        kind: MarkerKind.end,
                      ),
                  ],
                ),
              ),
              // The map keeps at least half of the screen.
              ConstrainedBox(
                constraints: BoxConstraints(maxHeight: limits.maxHeight / 2),
                child: SingleChildScrollView(
                  padding: const EdgeInsetsDirectional.all(Gaps.medium),
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.stretch,
                    spacing: Gaps.small,
                    children: _parts(texts),
                  ),
                ),
              ),
            ],
          ),
        ),
      ),
    );
  }

  List<Widget> _parts(Texts texts) {
    final pin = _pin;
    final canSet = pin != null && !isSending;
    return [
      if (pin != null) Text(texts.placeUnderPin(_numbersOf(pin))),
      if (_route case final route?) ...[
        Text(
          texts.routeLength((route.distanceMetres / 1000).toStringAsFixed(1)),
        ),
        Text(texts.routeTime((route.durationSeconds / 60).ceil())),
      ],
      if (failure case final failure?)
        FailureNotice(
          failure,
          // Between the same places there is no road the next time either.
          onTryAgain: switch (failure) {
            Refusal(code: ErrorCodes.routeNotFound) => null,
            _ => () => _findRoute().ignore(),
          },
        ),
      Row(
        spacing: Gaps.small,
        children: [
          for (final (text, set) in [
            (texts.startHere, () => _set(start: pin, end: _end)),
            (texts.endHere, () => _set(start: _start, end: pin)),
          ])
            Expanded(
              child: OutlinedButton(
                onPressed: canSet ? set : null,
                child: Text(text, textAlign: TextAlign.center),
              ),
            ),
        ],
      ),
      TextButton(
        onPressed: isSending || (_start ?? _end) == null ? null : _set,
        child: Text(texts.clear),
      ),
    ];
  }

  /// Six decimals, as the server reads and writes them.
  static String _numbersOf(GeoPoint place) => DirectionOfText.leftToRight(
    '${place.lat.toStringAsFixed(6)}, ${place.lng.toStringAsFixed(6)}',
  );
}
