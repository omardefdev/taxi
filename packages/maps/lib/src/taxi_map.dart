import 'dart:math';

import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:material_ui/material_ui.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_maps/src/library/map_library.dart';
import 'package:taxi_maps/src/library/maplibre.dart';
import 'package:taxi_maps/src/map_credit.dart';
import 'package:taxi_maps/src/map_keeper.dart';
import 'package:taxi_maps/src/map_marker.dart';
import 'package:taxi_maps/src/map_view.dart';
import 'package:taxi_maps/src/marker_picture.dart';
import 'package:taxi_ui/taxi_ui.dart';

/// The program that draws the maps. A test plays it.
final mapLibraryProvider = Provider<MapLibrary>((ref) => const MapLibre());

/// Moves the map of one screen. The screen closes it.
final class TaxiMapController extends ChangeNotifier {
  MapView? _view;

  /// Shows [view], as soon as the map can.
  void show(MapView view) {
    _view = view;
    notifyListeners();
  }

  MapView? _take() {
    final view = _view;
    _view = null;
    return view;
  }
}

/// The map of both apps (PLAN-12 section 3.4). A screen says what is on it, and says it again whenever
/// it changes. The style, its language, the credit and the state "not available" belong to the map.
///
/// It is as large as its place on the screen allows. It shows no position of the phone and asks for
/// no permission: a screen that knows a position gives it as a marker.
class TaxiMap extends ConsumerStatefulWidget {
  const TaxiMap({
    this.controller,
    this.opening,
    this.markers = const [],
    this.line = const [],
    this.covered = EdgeInsetsDirectional.zero,
    this.hasPin = false,
    this.canTurn = false,
    this.onRest,
    super.key,
  });

  final TaxiMapController? controller;

  /// What the map shows first. Null is the first view of the settings.
  final MapView? opening;

  /// Every identifier is there once.
  final List<MapMarker> markers;

  /// The places of a route, above the roads and below the names. `readRouteLine` reads them.
  final List<GeoPoint> line;

  /// The part that something else covers, such as a sheet. The middle of the map is the middle of the
  /// rest, and the pin and the credit stand there.
  final EdgeInsetsDirectional covered;

  /// Whether a pin stands in the middle.
  final bool hasPin;

  /// Whether two fingers turn and tilt the map.
  final bool canTurn;

  /// The place in the middle, each time that the map comes to rest.
  final ValueChanged<GeoPoint>? onRest;

  @override
  ConsumerState<TaxiMap> createState() => _TaxiMapState();
}

class _TaxiMapState extends ConsumerState<TaxiMap> {
  /// Null while the settings know no map.
  MapKeeper? _keeper;
  MapStart? _start;
  int _attempt = 0;
  Size _size = Size.zero;

  @override
  void initState() {
    super.initState();
    widget.controller?.addListener(_move);
  }

  @override
  void didChangeDependencies() {
    super.didChangeDependencies();
    _want();
  }

  @override
  void didUpdateWidget(TaxiMap before) {
    super.didUpdateWidget(before);
    if (before.controller != widget.controller) {
      before.controller?.removeListener(_move);
      widget.controller?.addListener(_move);
    }
    _want();
  }

  @override
  void dispose() {
    widget.controller?.removeListener(_move);
    _keeper?.close();
    super.dispose();
  }

  EdgeInsets get _covered => widget.covered.resolve(Directionality.of(context));

  Size get _visible {
    final size = _covered.deflateSize(_size);
    return Size(max(size.width, 0), max(size.height, 0));
  }

  /// Tells the keeper what the screen wants now. It builds nothing.
  void _want() {
    // Every identifier is there once.
    assert(
      {for (final marker in widget.markers) marker.id}.length ==
          widget.markers.length,
    );
    final settings = ref.read(settingsProvider).map;
    if (settings == null) {
      _keeper?.close();
      _keeper = null;
      _start = null;
      return;
    }
    final content = MapContent(
      style: settings.styleIn(ref.read(languageProvider)),
      markers: widget.markers,
      line: widget.line,
      covered: _covered,
    );
    if (_keeper case final keeper?) {
      keeper.want(content);
      return;
    }
    final colors = Theme.of(context).colorScheme;
    final pixels = MediaQuery.devicePixelRatioOf(context);
    _keeper = MapKeeper(
      wanted: content,
      look: LineLook(color: colors.primary, edgeColor: colors.surface),
      pictureOf: (kind) => MarkerPicture(kind, colors, pixels: pixels),
      visibleSize: () => _visible,
      onRest: (place) => widget.onRest?.call(place),
      onChanged: () => setState(() {}),
    );
    _move().ignore();
  }

  /// A screen may change what covers the map, or how large it is, together with the view. So the view
  /// waits for the end of the frame. Without a keeper it waits in the controller.
  Future<void> _move() async {
    // Between two frames nobody else may ask for the next one.
    WidgetsBinding.instance.ensureVisualUpdate();
    await WidgetsBinding.instance.endOfFrame;
    if (!mounted) {
      return;
    }
    if (_keeper case final keeper?) {
      if (widget.controller?._take() case final view?) {
        keeper.show(view, isAnimated: !MediaQuery.disableAnimationsOf(context));
      }
    }
  }

  void _tryAgain() {
    final keeper = _keeper;
    if (keeper == null) {
      ref.read(coreProvider).readSettings().ignore();
      return;
    }
    setState(() {
      if (!keeper.hasMap) {
        _attempt++;
        _start = null;
      }
      keeper.tryAgain();
    });
  }

  @override
  Widget build(BuildContext context) {
    ref
      ..listen(
        settingsProvider.select((settings) => settings.map),
        (_, _) => setState(_want),
      )
      ..listen(languageProvider, (_, _) => setState(_want));
    final texts = Texts.of(context);
    final colors = Theme.of(context).colorScheme;
    final keeper = _keeper;
    final state = keeper?.state ?? MapState.notAvailable;
    return Semantics(
      container: true,
      label: texts.map,
      child: Stack(
        fit: StackFit.expand,
        children: [
          if (keeper != null)
            LayoutBuilder(
              builder: (context, limits) {
                _size = limits.biggest;
                return KeyedSubtree(
                  key: ValueKey(_attempt),
                  child: ref
                      .watch(mapLibraryProvider)
                      .area(_start ??= _begin(), keeper),
                );
              },
            ),
          // Before its style the area of the library has no colour of its own.
          if (!(keeper?.hasStyle ?? false))
            ColoredBox(color: colors.surfaceContainer),
          Padding(
            padding: widget.covered,
            child: Stack(
              children: [
                if (widget.hasPin && (keeper?.hasStyle ?? false))
                  // The tip stands in the middle, so the pin is above it.
                  const IgnorePointer(
                    child: Center(
                      child: FractionalTranslation(
                        translation: Offset(0, -0.5),
                        child: MapPin(),
                      ),
                    ),
                  ),
                // At the top, so that the pin and the map stay free.
                switch (state) {
                  MapState.loading => LinearProgressIndicator(
                    semanticsLabel: texts.loading,
                  ),
                  // As high as its words, and it scrolls where the map is lower.
                  MapState.notAvailable => SingleChildScrollView(
                    padding: const EdgeInsetsDirectional.all(Gaps.medium),
                    child: Notice(
                      title: texts.mapNotShown,
                      icon: Icons.map_outlined,
                      isProblem: true,
                      children: [
                        OutlinedButton(
                          onPressed: _tryAgain,
                          child: Text(texts.tryAgain),
                        ),
                      ],
                    ),
                  ),
                  MapState.shown => const SizedBox.shrink(),
                },
                const Align(
                  alignment: AlignmentDirectional.bottomEnd,
                  child: _Credit(),
                ),
              ],
            ),
          ),
        ],
      ),
    );
  }

  MapStart _begin() {
    final settings = ref.read(settingsProvider).map!;
    final opening = widget.opening?.cameraFor(_visible);
    return MapStart(
      style: settings.styleIn(ref.read(languageProvider)),
      place: opening?.place ?? settings.firstPlace,
      zoom: opening?.zoom ?? settings.firstZoom,
      canTurn: widget.canTurn,
    );
  }
}

/// The line that the licences ask for. It is the same in both languages, and no state hides it.
class _Credit extends StatelessWidget {
  const _Credit();

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    return ColoredBox(
      color: theme.colorScheme.surface,
      child: Padding(
        padding: const EdgeInsetsDirectional.symmetric(
          horizontal: Gaps.small,
          vertical: Gaps.tiny / 2,
        ),
        child: Text(
          mapCredit,
          textDirection: TextDirection.ltr,
          style: theme.textTheme.bodySmall,
        ),
      ),
    );
  }
}
