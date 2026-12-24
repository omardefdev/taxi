import 'package:go_router/go_router.dart';
import 'package:material_ui/material_ui.dart';
import 'package:taxi_maps/src/temporary/map_screen.dart';
import 'package:taxi_ui/taxi_ui.dart';

/// The way from the temporary home of both apps to the map. PLAN-23 and PLAN-27 replace it, and the
/// screen behind it.
class MapPart extends StatelessWidget {
  const MapPart({super.key});

  static const _place = '/map';

  /// The screen behind the button, for the routes of an app.
  static final RouteBase route = GoRoute(
    path: _place,
    builder: (_, _) => const MapScreen(),
  );

  @override
  Widget build(BuildContext context) => OutlinedButton.icon(
    icon: const Icon(Icons.map_outlined),
    label: Text(Texts.of(context).map),
    onPressed: () => context.push(_place).ignore(),
  );
}
