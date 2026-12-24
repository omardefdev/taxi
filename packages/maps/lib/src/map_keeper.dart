import 'dart:async';

import 'package:flutter/foundation.dart';
import 'package:flutter/widgets.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_maps/src/library/map_library.dart';
import 'package:taxi_maps/src/map_marker.dart';
import 'package:taxi_maps/src/map_view.dart';

enum MapState { loading, shown, notAvailable }

/// What a screen wants to have on its map now.
@immutable
final class MapContent {
  const MapContent({
    required this.style,
    required this.markers,
    required this.line,
    required this.covered,
  });

  final String style;
  final List<MapMarker> markers;
  final List<GeoPoint> line;
  final EdgeInsets covered;
}

/// Brings a map to what a screen wants, one question after the other. It asks nothing before a style is
/// there, and asks for everything again after a new one, because a new style has nothing of ours.
final class MapKeeper implements MapListener {
  MapKeeper({
    required this._wanted,
    required this.look,
    required this.pictureOf,
    required this.visibleSize,
    required this.onRest,
    required this.onChanged,
  }) : _begun = _wanted.style {
    _wait();
  }

  /// How long a map may take before it counts as not available. When it comes later, it is shown.
  static const patience = Duration(seconds: 15);

  /// The first layer of the names of the map (PLAN-12 section 3.5).
  static const _names = 'name-';

  final LineLook look;
  final MapPicture Function(MarkerKind kind) pictureOf;

  /// The size of the part that nothing covers.
  final Size Function() visibleSize;

  /// The place in the middle, each time that the map comes to rest.
  final void Function(GeoPoint place) onRest;

  /// Something has changed that a widget shows.
  final VoidCallback onChanged;

  MapContent _wanted;
  (MapView, bool)? _wantedView;

  /// The style with which the area of the map began.
  String _begun;
  DrawnMap? _map;

  /// What the present style has of ours. Null while a style is on its way.
  _Added? _added;
  bool _isAsking = false;
  bool _isClosed = false;
  Timer? _timer;
  MapState _state = MapState.loading;

  MapState get state => _state;

  bool get hasMap => _map != null;

  bool get hasStyle => _added != null;

  /// Takes what a screen wants now. The caller builds its widget again.
  void want(MapContent content) {
    final isNewStyle = content.style != _wanted.style;
    _wanted = content;
    isNewStyle ? _loadStyle() : _ask();
  }

  /// Moves the map, as soon as it can.
  void show(MapView view, {required bool isAnimated}) {
    _wantedView = (view, isAnimated);
    _ask();
  }

  /// Asks for the style once more. The caller builds its widget again, and without a map it makes a
  /// new area.
  void tryAgain() {
    if (_map == null) {
      _begun = _wanted.style;
    }
    _loadStyle();
  }

  void close() {
    _isClosed = true;
    _timer?.cancel();
  }

  void _loadStyle() {
    _added = null;
    _wait();
    _map?.loadStyle(_wanted.style).ignore();
  }

  void _wait() {
    _state = MapState.loading;
    _timer?.cancel();
    _timer = Timer(patience, () => _change(MapState.notAvailable));
  }

  void _change(MapState state) {
    _timer?.cancel();
    if (_state != state && !_isClosed) {
      _state = state;
      onChanged();
    }
  }

  @override
  void mapMade(DrawnMap map) {
    _map = map;
    // The language may have changed while the area was made.
    if (_begun != _wanted.style) {
      _loadStyle();
    }
  }

  @override
  void styleLoaded() {
    if (_isClosed) {
      return;
    }
    _added = _Added();
    onChanged();
    _ask();
  }

  @override
  void mapDrawn() {
    if (hasStyle) {
      _change(MapState.shown);
    }
  }

  @override
  void mapRests(GeoPoint place) {
    if (!_isClosed) {
      onRest(place);
    }
  }

  @override
  void mapFailed() => _change(MapState.notAvailable);

  Future<void> _ask() async {
    if (_isAsking) {
      return;
    }
    _isAsking = true;
    for (var question = _next(); question != null; question = _next()) {
      await question;
    }
    _isAsking = false;
  }

  /// Asks for the next thing that is missing. Null when nothing is.
  Future<void>? _next() {
    final (map, added) = (_map, _added);
    if (map == null || added == null || _isClosed) {
      return null;
    }
    final MapContent(:line, :markers, :covered) = _wanted;
    if (added.pictures < MarkerKind.values.length) {
      final kind = MarkerKind.values[added.pictures++];
      return map.addPicture(kind.name, pictureOf(kind));
    }
    if (!added.hasLayers) {
      added.hasLayers = true;
      return map.layers().then((layers) => added.layers = layers);
    }
    if (added.line == null) {
      added.line = line;
      return map.addLine(
        line,
        look,
        below: added.layers.where((id) => id.startsWith(_names)).firstOrNull,
      );
    }
    if (added.markers == null) {
      added.markers = markers;
      return map.addMarkers(markers);
    }
    if (!_isSameLine(added.line!, line)) {
      added.line = line;
      return map.changeLine(line);
    }
    if (!listEquals(added.markers, markers)) {
      added.markers = markers;
      return map.changeMarkers(markers);
    }
    if (added.covered != covered) {
      added.covered = covered;
      return map.cover(covered);
    }
    if (_wantedView case (final view, final isAnimated)) {
      _wantedView = null;
      return map.moveTo(view.cameraFor(visibleSize()), isAnimated: isAnimated);
    }
    return null;
  }

  static bool _isSameLine(List<GeoPoint> one, List<GeoPoint> other) =>
      identical(one, other) ||
      one.length == other.length &&
          one.indexed.every((item) {
            final (index, GeoPoint(:lat, :lng)) = item;
            return lat == other[index].lat && lng == other[index].lng;
          });
}

/// What one style has of ours by now.
final class _Added {
  int pictures = 0;
  bool hasLayers = false;
  List<String> layers = const [];
  List<GeoPoint>? line;
  List<MapMarker>? markers;
  EdgeInsets covered = EdgeInsets.zero;
}
