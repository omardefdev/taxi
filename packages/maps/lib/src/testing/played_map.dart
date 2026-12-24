import 'package:material_ui/material_ui.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_maps/src/library/map_library.dart';
import 'package:taxi_maps/src/map_marker.dart';
import 'package:taxi_maps/src/map_view.dart';

/// A map that the test plays (PLAN-12 section 3.6). It keeps what the package asked for, and on the
/// screen it is a plain area. It fails when something is asked of a map without a style, when a layer
/// comes twice, and when something changes that is not there.
final class PlayedMap implements MapLibrary, DrawnMap {
  /// Whether the map service answers. While it does not, neither a style nor a tile arrives.
  bool isReachable = true;

  /// Whether the area of a map can be made at all.
  bool canBeMade = true;

  /// What was asked, in its order: the name of the question, and what it is about.
  final List<String> asked = [];

  /// How the last area began, and how many there were.
  MapStart? start;
  int areas = 0;

  /// The style that the map has. Null until it arrives.
  String? style;
  String? _coming;

  /// The layers of the present style, with those of the package.
  List<String> get layersNow => List.unmodifiable(_layers);
  List<String> _layers = [];

  final Set<String> pictures = {};
  List<GeoPoint>? line;
  LineLook? look;
  Map<String, MapMarker>? markers;

  /// How often each marker came onto the map without being there before.
  final Map<String, int> made = {};
  EdgeInsets covered = EdgeInsets.zero;
  MapCamera? camera;
  bool isAnimated = false;

  MapListener? _listener;

  /// The layers of a style: the roads, and the names above them.
  static const layersOfStyle = [
    'land',
    'road',
    'border-country',
    'name-other-place',
    'name-city',
  ];

  @override
  Widget area(MapStart start, MapListener listener) =>
      _Plain(() => _begin(start, listener));

  void _begin(MapStart start, MapListener listener) {
    areas++;
    this.start = start;
    camera = MapCamera(start.place, start.zoom);
    _listener = listener;
    style = null;
    _coming = start.style;
    if (canBeMade) {
      listener.mapMade(this);
      arrive();
    }
  }

  /// The style and the tiles arrive now, when the service is there.
  void arrive() {
    if (isReachable && _coming != null) {
      loadOnlyStyle();
      _listener!.mapDrawn();
    }
  }

  /// The style arrives, and the tiles do not.
  void loadOnlyStyle() {
    style = _coming;
    _coming = null;
    _layers = [...layersOfStyle];
    pictures.clear();
    line = null;
    markers = null;
    _listener!
      ..styleLoaded()
      ..mapRests(camera!.place);
  }

  /// The tiles arrive too.
  void mapDrawnNow() => _listener!.mapDrawn();

  /// A person has moved the map, and it rests over [place].
  void restOver(GeoPoint place) {
    camera = MapCamera(place, camera?.zoom);
    _listener!.mapRests(place);
  }

  /// The library says that it failed.
  void fail() => _listener!.mapFailed();

  void _ask(String question, {bool needsStyle = true}) {
    if (needsStyle && style == null) {
      throw StateError('Asked before a style: $question');
    }
    asked.add(question);
  }

  static T _there<T>(T? value) =>
      value ?? (throw StateError('This was never added'));

  void _addLayer(String layer, String? below) {
    if (_layers.contains(layer)) {
      throw StateError('Twice: $layer');
    }
    below == null
        ? _layers.add(layer)
        : _layers.insert(_layers.indexOf(below), layer);
  }

  @override
  Future<void> loadStyle(String style) async {
    _ask('style', needsStyle: false);
    this.style = null;
    _coming = style;
    // Not in the same moment, as with a real one.
    await Future<void>.value();
    arrive();
  }

  @override
  Future<List<String>> layers() async {
    _ask('layers');
    return layersNow;
  }

  @override
  Future<void> addPicture(String name, MapPicture picture) async {
    _ask('picture $name');
    pictures.add(name);
  }

  @override
  Future<void> addLine(
    List<GeoPoint> places,
    LineLook look, {
    String? below,
  }) async {
    _ask('line');
    _addLayer('line', below);
    line = places;
    this.look = look;
  }

  @override
  Future<void> changeLine(List<GeoPoint> places) async {
    _ask('change of the line');
    _there(line);
    line = places;
  }

  @override
  Future<void> addMarkers(List<MapMarker> markers) async {
    _ask('markers');
    _addLayer('markers', null);
    _take(markers);
  }

  @override
  Future<void> changeMarkers(List<MapMarker> markers) async {
    _ask('change of the markers');
    _there(this.markers);
    _take(markers);
  }

  void _take(List<MapMarker> markers) {
    final before = this.markers;
    this.markers = {for (final marker in markers) marker.id: marker};
    for (final marker in markers) {
      if (!pictures.contains(marker.kind.name)) {
        throw StateError('No picture: ${marker.kind.name}');
      }
      if (!(before?.containsKey(marker.id) ?? false)) {
        made.update(marker.id, (times) => times + 1, ifAbsent: () => 1);
      }
    }
  }

  @override
  Future<void> cover(EdgeInsets covered) async {
    _ask('cover');
    this.covered = covered;
  }

  @override
  Future<void> moveTo(MapCamera camera, {required bool isAnimated}) async {
    _ask('move');
    this.isAnimated = isAnimated;
    this.camera = MapCamera(camera.place, camera.zoom ?? this.camera?.zoom);
    _listener!.mapRests(camera.place);
  }
}

class _Plain extends StatefulWidget {
  const _Plain(this.onMade);

  final VoidCallback onMade;

  @override
  State<_Plain> createState() => _PlainState();
}

class _PlainState extends State<_Plain> {
  @override
  void initState() {
    super.initState();
    // The area of a real map answers later than the frame that builds it.
    WidgetsBinding.instance.addPostFrameCallback((_) => widget.onMade());
  }

  @override
  Widget build(BuildContext context) => ColoredBox(
    color: Theme.of(context).colorScheme.surfaceContainerHighest,
    child: const SizedBox.expand(),
  );
}
