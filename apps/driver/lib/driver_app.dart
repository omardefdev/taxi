import 'package:flutter/widgets.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_ui/taxi_ui.dart';

/// The root widget of the app of the driver. PLAN-07 gives it the theme, the
/// languages and the navigation.
class DriverApp extends StatelessWidget {
  const DriverApp({super.key});

  static const AppKind kind = AppKind.driver;

  @override
  Widget build(BuildContext context) {
    return Directionality(
      textDirection: AppLanguage.values.first.textDirection,
      child: ColoredBox(
        color: const Color(0xFFFFFFFF),
        child: Center(
          child: Text(
            kind.headerValue,
            style: const TextStyle(color: Color(0xFF000000), fontSize: 24),
          ),
        ),
      ),
    );
  }
}
