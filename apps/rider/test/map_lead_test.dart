import 'package:flutter_test/flutter_test.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_rider/state/map_lead.dart';

import 'played_rider_app.dart';

/// Whose movement a rest of the map was.
void main() {
  const start = GeoPoint(lat: 33.5, lng: 36.3);
  GeoPoint east(double metres) => PlayedRiderApp.beside(start, east: metres);

  test('a rest at the aim is none of the person', () {
    final lead = MapLead()..leadTo(start);
    for (final metres in [0.0, 3.0]) {
      lead.rest(east(metres));
      expect(lead.isOfApp, isTrue);
    }
    lead.rest(east(40));
    expect(lead.isOfApp, isFalse);
    // Until the app leads it somewhere again.
    lead.rest(start);
    expect(lead.isOfApp, isFalse);
    lead.leadTo(start);
    expect(lead.isOfApp, isTrue);
  });

  test('a movement that another one ended rests on its way', () {
    final lead = MapLead()
      ..leadTo(start)
      ..rest(start)
      ..leadTo(east(200))
      ..leadTo(east(500))
      ..rest(east(90));
    expect(lead.isOfApp, isTrue);
    // Beside it only the person brings the map.
    lead
      ..rest(PlayedRiderApp.beside(east(300), north: 4))
      ..rest(east(500));
    expect(lead.isOfApp, isTrue);
    // What is behind it is no aim any more.
    lead.rest(east(90));
    expect(lead.isOfApp, isFalse);
  });

  test('a map that comes late begins where it began', () {
    final lead = MapLead()..leadTo(start);
    for (var step = 1; step <= 30; step++) {
      lead.leadTo(east(100.0 * step));
    }
    lead.rest(start);
    expect(lead.isOfApp, isTrue);
    lead.rest(east(3000));
    expect(lead.isOfApp, isTrue);
  });

  test('a person who looks elsewhere leads it', () {
    final lead = MapLead()
      ..leadTo(start)
      ..leave();
    expect(lead.isOfApp, isFalse);
    lead.rest(start);
    expect(lead.isOfApp, isFalse);
  });
}
