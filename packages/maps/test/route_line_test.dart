import 'package:flutter_test/flutter_test.dart';
import 'package:taxi_core/testing.dart';
import 'package:taxi_maps/taxi_maps.dart';

/// AC-12-h: the text of a line.
void main() {
  List<(double, double)>? read(String text) =>
      readRouteLine(text)?.map((place) => (place.lat, place.lng)).toList();

  test('the sample of the server gives the same places as there', () {
    expect(read(PlayedServer.sampleLine), [
      (33.510811, 36.283433),
      (33.51055, 36.283432),
      (33.510511, 36.283415),
    ]);
  });

  test('the ends of the earth and an empty line are lines', () {
    expect(read(''), isEmpty);
    expect(read('_gdtjD_oiivI??'), [(90.0, 180.0), (90.0, 180.0)]);
    expect(read('~fdtjD~niivI'), [(-90.0, -180.0)]);
  });

  test('a text that is no line gives none', () {
    for (final text in [
      'uxi|~@',
      'uxi|~@qaqedAhO',
      'uxi|~',
      '33.51 36.28',
      'سسسس',
      '~~~~~~~~~~~~',
      '____________?',
      '_gdtjD_oiivI@?C?',
      'agdtjD?',
    ]) {
      expect(read(text), isNull, reason: text);
    }
  });
}
