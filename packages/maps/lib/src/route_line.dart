import 'package:taxi_core/taxi_core.dart';

/// Reads the text of the line of a route into its places. The text has the form that the server
/// describes: an encoded polyline with six decimals. A text that is no line gives null.
List<GeoPoint>? readRouteLine(String text) {
  final places = <GeoPoint>[];
  final letters = text.codeUnits.iterator;
  var (lat, lng) = (0, 0);
  while (letters.moveNext()) {
    final north = _step(letters);
    if (north == null || !letters.moveNext()) {
      return null;
    }
    final east = _step(letters);
    if (east == null) {
      return null;
    }
    lat += north;
    lng += east;
    if (lat.abs() > 90 * _parts || lng.abs() > 180 * _parts) {
      return null;
    }
    places.add(GeoPoint(lat: lat / _parts, lng: lng / _parts));
  }
  return places;
}

const _parts = 1000000;

/// The longest step is from one end of the earth to the other, and has six letters.
const _mostLetters = 6;

/// The number that begins at the current letter: five bits in a letter, the lowest first, and the
/// sign in the last bit of all.
int? _step(Iterator<int> letters) {
  var number = 0;
  for (var i = 0; i < _mostLetters; i++) {
    final bits = letters.current - 63;
    if (bits < 0 || bits > 63) {
      return null;
    }
    number |= (bits & 31) << (5 * i);
    if (bits < 32) {
      return number.isOdd ? ~(number >> 1) : number >> 1;
    }
    if (!letters.moveNext()) {
      return null;
    }
  }
  return null;
}
