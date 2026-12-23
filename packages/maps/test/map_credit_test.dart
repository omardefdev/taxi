import 'package:flutter_test/flutter_test.dart';
import 'package:taxi_maps/taxi_maps.dart';

void main() {
  test('the credit line has the words that N-15 requires', () {
    expect(mapCredit, '\u00A9 OpenMapTiles \u00A9 OpenStreetMap contributors');
  });
}
