import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_ui/taxi_ui.dart';

/// The two apps without their own screens. What both do in the same way is tested with each of them.
final bothApps = [
  for (final app in AppKind.values)
    AppParts(app: app, home: (_) => const TemporaryHomeScreen()),
];
