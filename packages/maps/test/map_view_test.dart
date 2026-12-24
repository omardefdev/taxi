import 'dart:math';

import 'package:flutter/widgets.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_maps/src/map_view.dart';

/// AC-12-g: where a map looks to show the whole of something.
void main() {
  const visible = Size(400, 600);

  /// Where a place stands in the part that a person sees, as every map of the web counts.
  Offset pointOf(GeoPoint place, MapCamera camera) {
    final world = 512 * pow(2, camera.zoom!).toDouble();
    Offset onWorld(GeoPoint place) => Offset(
      (place.lng + 180) / 360 * world,
      (1 - log(tan(pi / 4 + place.lat * pi / 360)) / pi) / 2 * world,
    );
    return onWorld(place) - onWorld(camera.place) + visible.center(Offset.zero);
  }

  test(
    'a place stands in the middle, with its zoom or with the present one',
    () {
      const place = GeoPoint(lat: 33.5, lng: 36.3);

      expect(const MapView.place(place).cameraFor(visible).zoom, isNull);
      expect(const MapView.place(place, zoom: 15).cameraFor(visible).zoom, 15);
      expect(const MapView.place(place).cameraFor(visible).place, same(place));
    },
  );

  test('the whole touches the margin and nothing goes beyond it', () {
    for (final (places, isWide) in const [
      (
        [
          GeoPoint(lat: 33.50, lng: 36.20),
          GeoPoint(lat: 33.51, lng: 36.35),
          GeoPoint(lat: 33.49, lng: 36.28),
        ],
        true,
      ),
      // From Damascus to Aleppo.
      (
        [GeoPoint(lat: 33.51, lng: 36.28), GeoPoint(lat: 36.21, lng: 37.12)],
        false,
      ),
    ]) {
      const margin = 30.0;
      final camera = MapView.whole(places, margin: margin).cameraFor(visible);
      final points = [for (final place in places) pointOf(place, camera)];
      double least(double Function(Offset) of) => points.map(of).reduce(min);
      double most(double Function(Offset) of) => points.map(of).reduce(max);

      final (west, east) = (least((p) => p.dx), most((p) => p.dx));
      final (north, south) = (least((p) => p.dy), most((p) => p.dy));
      expect(west + east, moreOrLessEquals(visible.width, epsilon: 0.01));
      expect(north + south, moreOrLessEquals(visible.height, epsilon: 0.01));
      expect(west, greaterThanOrEqualTo(margin - 0.01));
      expect(north, greaterThanOrEqualTo(margin - 0.01));
      expect(isWide ? west : north, moreOrLessEquals(margin, epsilon: 0.01));
    }
  });

  test('one place, two that are the same, and no space give a view', () {
    const place = GeoPoint(lat: 33.5, lng: 36.3);

    for (final places in [
      [place],
      [place, place],
    ]) {
      final camera = MapView.whole(places).cameraFor(visible);
      expect(camera.zoom, MapZoom.nearestWhole);
      expect(camera.place.lat, moreOrLessEquals(33.5, epsilon: 1e-9));
      expect(camera.place.lng, moreOrLessEquals(36.3, epsilon: 1e-9));
    }
    const far = [place, GeoPoint(lat: 36.2, lng: 37.1)];
    expect(
      const MapView.whole(far).cameraFor(Size.zero).zoom,
      MapZoom.smallest,
    );
  });
}
