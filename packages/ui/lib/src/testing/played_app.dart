import 'package:flutter/widgets.dart';
import 'package:flutter_riverpod/misc.dart' show Override;
import 'package:flutter_test/flutter_test.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_core/testing.dart';
import 'package:taxi_ui/src/components/code_field.dart';
import 'package:taxi_ui/src/components/phone_field.dart';
import 'package:taxi_ui/src/l10n/generated/texts.dart';
import 'package:taxi_ui/src/start/app_parts.dart';
import 'package:taxi_ui/src/start/taxi_app.dart';
import 'package:taxi_ui/src/state/links.dart';
import 'package:taxi_ui/src/state/providers.dart';
import 'package:taxi_ui/src/testing/checks.dart';

/// A whole app on a phone that the test plays: the real screens, the real navigation and the real
/// core. Only the server, the stores and the other apps of the phone are played.
///
/// At the end of each test it searches the log and the stores for the phone number, the code, the
/// name and the tokens. An app with more of its own to play extends it.
base class PlayedApp {
  PlayedApp(this.tester, this.parts) : phone = PlayedPhone(parts.app) {
    addTearDown(() {
      _log.stop();
      expectNoLeak(phone, lines: _log.lines, secrets: secrets);
    });
  }

  /// The number that the tests type, and its other form.
  static const number = '0944123456';
  static const numberInFull = '+963944123456';

  final WidgetTester tester;
  final AppParts parts;
  final PlayedPhone phone;
  final PlayedLinks links = PlayedLinks();
  final _log = LinesOfLog();
  TaxiCore? _core;

  PlayedServer get server => phone.server;

  TaxiCore get core => _core!;

  List<String> get lines => _log.lines;

  /// Whatever is in none of them.
  List<String> get secrets => [
    for (final digits in [number.substring(1), PlayedServer.rightCode]) ...[
      digits,
      inArabicIndicDigits(digits),
    ],
    ?server.name,
  ];

  /// What takes the place of the real parts of the phone.
  List<Override> get overrides => [linksProvider.overrideWithValue(links)];

  /// As an Arabic keyboard writes it.
  static String inArabicIndicDigits(String digits) => String.fromCharCodes([
    for (final digit in digits.codeUnits) digit - 0x30 + 0x660,
  ]);

  /// Runs a part of a test and collects everything that it writes to the log, `print` too.
  Future<void> recorded(Future<void> Function() body) => _log.during(body);

  Texts get texts => lookupTexts(Locale(core.language.value.code));

  /// Opens the app, as often as the test wants. It is closed before.
  Future<void> start() async {
    final isHolding = server.isHolding;
    await stop();
    if (isHolding) {
      server.hold();
    }
    _core = await phone.start();
    await tester.pumpWidget(
      TaxiApp(core: core, parts: parts, overrides: overrides),
    );
    await tester.pumpAndSettle();
  }

  Future<void> stop() async {
    server.letGo();
    // A request starts with a timer.
    await tester.pump(Duration.zero);
    await tester.pumpWidget(const SizedBox());
  }

  /// The app goes to the background and comes back.
  Future<void> leaveAndComeBack() async {
    await leave();
    await comeBack();
  }

  /// The person sees another app now.
  Future<void> leave() => _live(const [
    AppLifecycleState.inactive,
    AppLifecycleState.hidden,
    AppLifecycleState.paused,
  ]);

  Future<void> comeBack() => _live(const [
    AppLifecycleState.hidden,
    AppLifecycleState.inactive,
    AppLifecycleState.resumed,
  ]);

  Future<void> _live(List<AppLifecycleState> states) async {
    states.forEach(tester.binding.handleAppLifecycleStateChanged);
    await tester.pumpAndSettle();
  }

  Future<void> tap(String text) async {
    final target = find.text(text);
    await tester.ensureVisible(target);
    await tester.pumpAndSettle();
    await tester.tap(target);
    await tester.pumpAndSettle();
  }

  /// Goes from the home to where the person changes the language and signs out. The temporary home has both.
  Future<void> openAccount() async {}

  /// Changes the language with the switch in the bar.
  Future<void> switchLanguage() => tap(
    core.language.value == AppLanguage.arabic ? texts.english : texts.arabic,
  );

  /// Presses a button that shows a sign alone, by the words that a screen reader says.
  Future<void> tapSign(String label) async {
    final target = find.byTooltip(label);
    await tester.ensureVisible(target);
    await tester.pumpAndSettle();
    await tester.tap(target);
    await tester.pumpAndSettle();
  }

  Future<void> sendNumber([String typed = number]) async {
    await tester.enterText(find.byType(PhoneField), typed);
    await tester.pump();
    await tap(texts.sendCode);
  }

  Future<void> sendCode([String typed = PlayedServer.rightCode]) async {
    await tester.enterText(find.byType(CodeField), typed);
    await tester.pump();
    await tap(texts.signIn);
  }

  Future<void> signIn() async {
    await sendNumber();
    await sendCode();
  }
}

/// Makes the app of one test.
typedef PlayedAppOf = PlayedApp Function(WidgetTester tester);

/// The dialer and the browser of the played phone.
final class PlayedLinks implements Links {
  /// Whether the phone has an app for them.
  bool isThere = true;
  final List<String> dialled = [];
  final List<Uri> opened = [];

  @override
  Future<bool> dial(String phone) async {
    dialled.add(phone);
    return isThere;
  }

  @override
  Future<bool> open(Uri address) async {
    opened.add(address);
    return isThere;
  }
}
