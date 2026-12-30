import 'package:flutter_test/flutter_test.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_core/testing.dart';

void main() {
  // From 33.5, 36.3 a thousandth of a degree to the north, and then two to the east.
  final line = DrivenLine(r'_ut{~@_mqfdAo}@??_|B');

  test('a line has its corners and its length', () {
    expect(
      [for (final corner in line.corners) (corner.lat, corner.lng)],
      [(33.5, 36.3), (33.501, 36.3), (33.501, 36.302)],
    );
    // One degree to the north has 111,195 metres, and one to the east as many as the latitude leaves.
    expect(line.metres, closeTo(111.2 + 185.4, 0.2));
  });

  test('a place is after its part of the way, also behind a corner', () {
    (double, double) after(double part) {
      final GeoPoint(:lat, :lng) = line.placeAfter(part);
      return (lat, lng);
    }

    expect(after(0), (33.5, 36.3));
    expect(after(55.6 / line.metres).$1, closeTo(33.5005, 0.00001));
    expect(after(1), (33.501, 36.302));
    expect(after(2), after(1));
    final (corner, behind) = (line.placeAfter(0.6), line.placeAfter(0.8));
    expect(corner.lat, 33.501);
    expect(
      DrivenLine.metresBetween(corner, behind),
      closeTo(line.metres * 0.2, 0.2),
    );
  });
}
