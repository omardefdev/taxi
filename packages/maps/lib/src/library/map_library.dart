import 'dart:typed_data';

import 'package:flutter/widgets.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_maps/src/map_marker.dart';
import 'package:taxi_maps/src/map_view.dart';

/// The program that draws a map. One file of this package speaks to the real one, and the tests play
/// another (PLAN-12 section 3.6).
abstract interface class MapLibrary {
  /// The area of a map, which begins as [start] says and tells [listener] what happens. It ends when
  /// the widget leaves the screen, and says nothing more then.
  Widget area(MapStart start, MapListener listener);
}

/// How the area of a map begins.
@immutable
final class MapStart {
  const MapStart({
    required this.style,
    required this.place,
    required this.zoom,
    required this.canTurn,
  });

  final String style;
  final GeoPoint place;
  final double zoom;

  /// Whether two fingers turn and tilt the map.
  final bool canTurn;
}

/// What the area of a map tells.
abstract interface class MapListener {
  /// The area is there, and takes what a [DrawnMap] can do. Its first style is on its way.
  void mapMade(DrawnMap map);

  /// The style is there. A new style has nothing of what was added to the one before.
  void styleLoaded();

  /// Everything that the view needs has arrived and is drawn.
  void mapDrawn();

  /// The map moves no more, and [place] is in the middle of the part that nothing covers. After each
  /// style it is told too, so that a screen knows the first place.
  void mapRests(GeoPoint place);

  /// The library could not do what it was asked for.
  void mapFailed();
}

/// A map that is there. No method fails: a failure is told to the [MapListener].
abstract interface class DrawnMap {
  /// Takes another style, or asks for the same one once more.
  Future<void> loadStyle(String style);

  /// The identifiers of the layers of the style, from the lowest to the highest.
  Future<List<String>> layers();

  Future<void> addPicture(String name, MapPicture picture);

  /// Adds the layers of the one line, below the layer [below]. Without it they are on top.
  Future<void> addLine(List<GeoPoint> places, LineLook look, {String? below});

  Future<void> changeLine(List<GeoPoint> places);

  /// Adds the layer of the markers on top of everything.
  Future<void> addMarkers(List<MapMarker> markers);

  /// Replaces the whole set in one step.
  Future<void> changeMarkers(List<MapMarker> markers);

  /// Says which part of the area something else covers.
  Future<void> cover(EdgeInsets covered);

  Future<void> moveTo(MapCamera camera, {required bool isAnimated});
}

/// A picture that the package draws itself. Nobody draws it before a library asks for it.
abstract interface class MapPicture {
  /// How many pixels of the picture stand on one point of the screen.
  double get pixels;

  Future<Uint8List> png();
}

/// How a line looks: a line in [color], with an edge in [edgeColor] on both sides.
@immutable
final class LineLook {
  const LineLook({required this.color, required this.edgeColor});

  /// The width of the line, and with both edges, in points.
  static const double width = 6;
  static const double widthWithEdges = 10;

  final Color color;
  final Color edgeColor;
}
