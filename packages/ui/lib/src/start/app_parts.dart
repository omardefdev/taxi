import 'package:flutter/widgets.dart';
import 'package:go_router/go_router.dart';
import 'package:taxi_core/taxi_core.dart';

/// What one app has of its own. Everything else is the same in both.
final class AppParts {
  const AppParts({
    required this.app,
    required this.home,
    this.welcome,
    this.registration,
    this.routes = const [],
  });

  final AppKind app;
  final WidgetBuilder home;

  /// The first screen on a new phone. Null: the app begins with the sign-in.
  final WidgetBuilder? welcome;

  /// The registration of a new account. Null: the app never offers one (F-01 BR-9).
  final WidgetBuilder? registration;

  /// The screens behind the home. Only somebody with an account reaches them.
  final List<RouteBase> routes;
}
