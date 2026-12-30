import 'package:flutter/widgets.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:taxi_core/taxi_core.dart';

/// What one app has of its own. Everything else is the same in both.
final class AppParts {
  const AppParts({
    required this.app,
    required this.home,
    this.welcome,
    this.registration,
    this.deletion,
    this.routes = const [],
    this.services = const [],
  });

  final AppKind app;
  final WidgetBuilder home;

  /// The first screen on a new phone. Null: the app begins with the sign-in.
  final WidgetBuilder? welcome;

  /// The registration of a new account. Null: the app never offers one (F-01 BR-9).
  final WidgetBuilder? registration;

  /// The deletion of the account, for everybody who has one, also before the end of the registration
  /// and after a block. Null: the app has none.
  final WidgetBuilder? deletion;

  /// The screens behind the home. Only somebody with an account reaches them.
  final List<RouteBase> routes;

  /// What works beside the screens from the start of the app to its end, whatever it shows. Each one
  /// closes what it made when its provider ends.
  final List<Provider<Object>> services;
}
