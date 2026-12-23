import 'package:flutter/widgets.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_ui/src/screens/build_problem_screen.dart';
import 'package:taxi_ui/src/start/app_parts.dart';
import 'package:taxi_ui/src/start/taxi_app.dart';

/// Starts an app: `main` of both calls nothing else. The first screen does not wait for the network.
Future<void> startApp(AppParts parts) async {
  WidgetsFlutterBinding.ensureInitialized();
  AppLog.takeUncaught();
  try {
    final core = await TaxiCore.open(parts.app);
    runApp(TaxiApp(core: core, parts: parts));
  } on ServerAddressProblem catch (problem) {
    runApp(BuildProblemApp(problem));
  }
}
