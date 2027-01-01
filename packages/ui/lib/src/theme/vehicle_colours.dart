import 'package:material_ui/material_ui.dart';
import 'package:taxi_core/taxi_core.dart';

/// The dot beside the name of the colour of a vehicle (PLAN-25 section 3.7). They are the colours of things and not of
/// the brand, so they stay when the brand comes.
abstract final class VehicleColours {
  /// Null for a colour that this version of the app does not know.
  static Color? of(VehicleColour colour) => switch (colour) {
    VehicleColour.white => const Color(0xFFFFFFFF),
    VehicleColour.black => const Color(0xFF111111),
    VehicleColour.silver => const Color(0xFFC4C8CC),
    VehicleColour.grey => const Color(0xFF7A7F85),
    VehicleColour.yellow => const Color(0xFFF5C400),
    VehicleColour.red => const Color(0xFFC62828),
    VehicleColour.blue => const Color(0xFF1E56B0),
    VehicleColour.green => const Color(0xFF2E7D32),
    VehicleColour.brown => const Color(0xFF6D4326),
    VehicleColour.beige => const Color(0xFFE3D3B0),
    VehicleColour.orange => const Color(0xFFEF7B00),
    VehicleColour.gold => const Color(0xFFC79A2B),
    VehicleColour.unknown => null,
  };
}
