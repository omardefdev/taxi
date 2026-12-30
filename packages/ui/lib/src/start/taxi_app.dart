import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_riverpod/misc.dart' show Override;
import 'package:go_router/go_router.dart';
import 'package:material_ui/material_ui.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_ui/src/l10n/generated/texts.dart';
import 'package:taxi_ui/src/screens/blocked_screen.dart';
import 'package:taxi_ui/src/screens/code_screen.dart';
import 'package:taxi_ui/src/screens/phone_screen.dart';
import 'package:taxi_ui/src/screens/update_screen.dart';
import 'package:taxi_ui/src/start/app_parts.dart';
import 'package:taxi_ui/src/start/navigation.dart';
import 'package:taxi_ui/src/state/providers.dart';
import 'package:taxi_ui/src/state/sign_in_flow.dart';
import 'package:taxi_ui/src/theme/taxi_theme.dart';

/// The root of both apps: the theme, the language, the navigation, and the life of the core.
class TaxiApp extends StatelessWidget {
  const TaxiApp({
    required this.core,
    required this.parts,
    this.overrides = const [],
    super.key,
  });

  /// It is loaded already. The app closes it.
  final TaxiCore core;
  final AppParts parts;

  /// What a test replaces.
  final List<Override> overrides;

  @override
  Widget build(BuildContext context) => ProviderScope(
    overrides: [coreProvider.overrideWithValue(core), ...overrides],
    observers: const [_Unexpected()],
    // The base repeats what may be repeated. A provider does not do it again.
    retry: (_, _) => null,
    child: _Root(core, parts),
  );
}

class _Root extends ConsumerStatefulWidget {
  const _Root(this.core, this.parts);

  final TaxiCore core;
  final AppParts parts;

  @override
  ConsumerState<_Root> createState() => _RootState();
}

class _RootState extends ConsumerState<_Root> {
  late final AppLifecycleListener _life;
  late final GoRouter _router;

  @override
  void initState() {
    super.initState();
    final core = widget.core;
    final parts = widget.parts;
    _life = AppLifecycleListener(
      onResume: core.comeToFront,
      // Not when it only loses the focus, for example to a question of the phone.
      onHide: core.goToBack,
    );
    core.comeToFront();
    parts.services.forEach(ref.read);
    _router = GoRouter(
      initialLocation: Places.home,
      refreshListenable: Listenable.merge([
        core.session,
        core.settings,
        core.isWelcomed,
      ]),
      redirect: (_, wanted) => Places.of(
        wanted.matchedLocation,
        isUpdateNeeded: core.settings.value.isUpdateNeeded,
        session: core.session.value,
        isWelcomeOpen: parts.welcome != null && !core.isWelcomed.value,
        hasRegistration: parts.registration != null,
        hasDeletion: parts.deletion != null,
        isCodeSent: ref.read(signInProvider) != null,
      ),
      onException: (_, _, router) => router.go(Places.home),
      routes: [
        if (parts.welcome case final welcome?) _route(Places.welcome, welcome),
        if (parts.registration case final registration?)
          _route(Places.registration, registration),
        if (parts.deletion case final deletion?)
          _route(Places.deletion, deletion),
        GoRoute(
          path: Places.signIn,
          builder: (_, _) => const PhoneScreen(),
          routes: [
            GoRoute(
              path: Places.code.substring(Places.signIn.length + 1),
              builder: (_, _) => const CodeScreen(),
            ),
          ],
        ),
        _route(
          Places.blocked,
          (_) => BlockedScreen(hasDeletion: parts.deletion != null),
        ),
        _route(Places.update, (_) => const UpdateScreen()),
        _route(Places.home, parts.home),
        ...parts.routes,
      ],
    );
  }

  static GoRoute _route(String place, WidgetBuilder screen) =>
      GoRoute(path: place, builder: (context, _) => screen(context));

  @override
  void dispose() {
    _life.dispose();
    _router.dispose();
    widget.core.close();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) => MaterialApp.router(
    debugShowCheckedModeBanner: false,
    onGenerateTitle: (context) => switch (widget.parts.app) {
      AppKind.rider => Texts.of(context).appOfRider,
      AppKind.driver => Texts.of(context).appOfDriver,
    },
    theme: TaxiTheme.light,
    // The app decides its language and never follows the one of the phone (F-01/AC-9).
    locale: Locale(ref.watch(languageProvider).code),
    supportedLocales: Texts.supportedLocales,
    localizationsDelegates: Texts.localizationsDelegates,
    routerConfig: _router,
  );
}

/// Riverpod keeps the failures of its providers. One that is no answer of the server is a mistake in
/// the code, and it belongs into the log like every other.
final class _Unexpected extends ProviderObserver {
  const _Unexpected();

  @override
  void providerDidFail(
    ProviderObserverContext context,
    Object error,
    StackTrace stackTrace,
  ) {
    if (error is! ApiFailure) {
      AppLog.failure(error, stackTrace);
    }
  }
}
