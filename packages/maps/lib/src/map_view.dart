import 'dart:math';

import 'package:flutter/widgets.dart';
import 'package:taxi_core/taxi_core.dart';

/// The limits of the zoom, in the steps of the style.
abstract final class MapZoom {
  /// The whole country.
  static const double smallest = 5;

  /// A single house. The style has nothing more to show behind it.
  static const double largest = 19;

  /// The whole of some places never comes nearer, so that two places in one street still show the
  /// streets around them.
  static const double nearestWhole = 16;
}

/// Where a map looks. Without [zoom] it keeps the one that it has.
@immutable
final class MapCamera {
  const MapCamera(this.place, [this.zoom]);

  final GeoPoint place;
  final double? zoom;
}

/// What a person shall see of the map.
sealed class MapView {
  const MapView();

  /// One place in the middle.
  const factory MapView.place(GeoPoint place, {double? zoom}) = PlaceView;

  /// The whole of a line or of some places, with north on top. There is at least one.
  const factory MapView.whole(List<GeoPoint> places, {double margin}) =
      WholeView;

  /// Where the map has to look for it, when nothing covers a part of the size [visible].
  MapCamera cameraFor(Size visible);
}

final class PlaceView extends MapView {
  const PlaceView(this.place, {this.zoom});

  final GeoPoint place;
  final double? zoom;

  @override
  MapCamera cameraFor(Size visible) => MapCamera(place, zoom);
}

final class WholeView extends MapView {
  const WholeView(this.places, {this.margin = 48});

  final List<GeoPoint> places;

  /// The distance to every edge, in points. A marker at the end of a line needs some.
  final double margin;

  /// The side of the whole world at zoom 0, in points.
  static const _world = 512;

  @override
  MapCamera cameraFor(Size visible) {
    // On the map of the world, which is a square with the side 1.
    final across = [for (final place in places) _across(place.lng)];
    final down = [for (final place in places) _down(place.lat)];
    final (west, east) = (across.reduce(min), across.reduce(max));
    final (north, south) = (down.reduce(min), down.reduce(max));
    double zoomFor(double part, double points) =>
        log(max(points - 2 * margin, 1) / (part * _world)) / ln2;
    final zoom = min(
      zoomFor(east - west, visible.width),
      zoomFor(south - north, visible.height),
    );
    return MapCamera(
      GeoPoint(
        lat: _lat((north + south) / 2),
        lng: (west + east) / 2 * 360 - 180,
      ),
      zoom.clamp(MapZoom.smallest, MapZoom.nearestWhole),
    );
  }

  static double _across(double lng) => (lng + 180) / 360;

  static double _down(double lat) =>
      (1 - log(tan(pi / 4 + lat * pi / 360)) / pi) / 2;

  static double _lat(double down) =>
      atan(exp((1 - 2 * down) * pi)) * 360 / pi - 90;
}
