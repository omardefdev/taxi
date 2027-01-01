import 'package:taxi_core/src/client/taxi_client.dart';

/// Who takes the trips of a played server, and with which vehicle. Everything about the person and the vehicle
/// is invented.
final class PlayedDriver {
  const PlayedDriver({
    required this.firstName,
    required this.average,
    required this.phone,
    required this.plate,
    required this.arabicType,
    required this.englishType,
    required this.colour,
    required this.arabicColour,
    required this.englishColour,
    required this.mark,
  });

  /// The driver of a test that names no other one.
  static const first = PlayedDriver(
    firstName: 'سامر',
    average: 4.8,
    phone: '+963955000731',
    plate: '731-204',
    arabicType: 'كيا ريو',
    englishType: 'Kia Rio',
    colour: VehicleColour.white,
    arabicColour: 'أبيض',
    englishColour: 'White',
    mark: 'شريط أزرق',
  );

  /// The one who comes after the first one gave the trip back. Few have rated this driver, and the vehicle has no
  /// mark.
  static const second = PlayedDriver(
    firstName: 'ريم',
    average: null,
    phone: '+963955000732',
    plate: '508-366',
    arabicType: 'هيونداي أفانتي',
    englishType: 'Hyundai Avante',
    colour: VehicleColour.yellow,
    arabicColour: 'أصفر',
    englishColour: 'Yellow',
    mark: null,
  );

  final String? firstName;
  final double? average;

  /// The number in the form E.164. Null when nobody knows the account any more.
  final String? phone;
  final String plate;
  final String arabicType;
  final String englishType;
  final VehicleColour colour;
  final String arabicColour;
  final String englishColour;
  final String? mark;

  TripVehicleAnswer vehicleIn(String language) => TripVehicleAnswer(
    plate: plate,
    typeName: language == 'en' ? englishType : arabicType,
    colour: colour,
    colourName: language == 'en' ? englishColour : arabicColour,
    mark: mark,
  );
}

/// The final fare of a test that names no other one. Its parts add up to the total.
const playedFinalFare = FinalFareAnswer(
  total: Money(amount: '25500.00', currency: 'SYP'),
  flagFall: Money(amount: '5000.00', currency: 'SYP'),
  distance: Money(amount: '17437.50', currency: 'SYP'),
  time: Money(amount: '3120.00', currency: 'SYP'),
  minimum: Money(amount: '0.00', currency: 'SYP'),
  rounding: Money(amount: '-57.50', currency: 'SYP'),
  distanceMetres: 7850,
  durationSeconds: 1560,
  distanceMethod: DistanceMethod.matched,
);
