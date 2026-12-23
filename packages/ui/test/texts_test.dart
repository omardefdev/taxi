import 'package:flutter/widgets.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_ui/taxi_ui.dart';

void main() {
  test('the texts exist in the languages of the apps, and in no other', () {
    expect(
      Texts.supportedLocales.map((locale) => locale.languageCode),
      AppLanguage.values.map((language) => language.code),
    );
  });

  test('a number in an Arabic text has Western digits', () {
    final texts = lookupTexts(const Locale('ar'));
    expect(texts.attemptsLeft(12), endsWith('12'));
    expect(texts.digitsTyped(3, 6), allOf(contains('3'), contains('6')));
  });

  test('the rest of a time ends exactly at its end', () {
    for (final (left, text) in const [
      (Duration(minutes: 2), '2:00'),
      (Duration(seconds: 65), '1:05'),
      (Duration(milliseconds: 59001), '1:00'),
      (Duration(milliseconds: 1), '0:01'),
      (Duration.zero, '0:00'),
      (Duration(seconds: -4), '0:00'),
      (Duration(hours: 1, seconds: 5), '1:00:05'),
      (Duration(hours: 23, minutes: 59, seconds: 59), '23:59:59'),
    ]) {
      expect(timeText(left), text, reason: '$left');
    }
  });

  testWidgets('a build without an address says what is missing', (
    tester,
  ) async {
    for (final language in AppLanguage.values) {
      for (final problem in ServerAddressProblem.values) {
        await tester.pumpWidget(
          BuildProblemApp(problem, language: language, key: UniqueKey()),
        );
        await tester.pumpAndSettle();
        expect(
          Directionality.of(tester.element(find.byType(ScreenBody))),
          language.textDirection,
        );
        expect(find.textContaining('TAXI_SERVER_URL'), findsOneWidget);
      }
    }
  });
}
