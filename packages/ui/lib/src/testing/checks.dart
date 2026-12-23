import 'package:flutter/rendering.dart';
import 'package:flutter/widgets.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:taxi_core/testing.dart';

/// Checks that every text of the screen is there from its first letter to its last one, and inside
/// of the phone from side to side (C-01/AC-7).
void expectWholeTexts(WidgetTester tester) {
  expect(tester.takeException(), isNull);
  final width = tester.view.physicalSize.width / tester.view.devicePixelRatio;
  final texts = tester.renderObjectList<RenderParagraph>(
    find.byElementPredicate(
      (element) => element.renderObject is RenderParagraph,
    ),
  );
  expect(texts, isNotEmpty);
  for (final text in texts) {
    final words = text.text.toPlainText();
    final size = text.size;
    expect(
      text.didExceedMaxLines,
      isFalse,
      reason: 'Lines are missing: $words',
    );
    expect(
      size.width + 1,
      greaterThanOrEqualTo(
        text.softWrap
            ? text.getMinIntrinsicWidth(double.infinity)
            : text.getMaxIntrinsicWidth(double.infinity),
      ),
      reason: 'Too narrow: $words',
    );
    expect(
      size.height + 1,
      greaterThanOrEqualTo(text.getMinIntrinsicHeight(size.width)),
      reason: 'Too low: $words',
    );
    // The whole rectangle, because an arrow is mirrored in Arabic.
    final place = MatrixUtils.transformRect(
      text.getTransformTo(null),
      Offset.zero & size,
    );
    expect(place.left, greaterThanOrEqualTo(-1), reason: 'Outside: $words');
    expect(
      place.right,
      lessThanOrEqualTo(width + 1),
      reason: 'Outside: $words',
    );
  }
}

/// Checks what everybody needs who sees or touches less well: the size of what is touched, a name
/// for each of it, and the contrast.
Future<void> expectUsable(WidgetTester tester) async {
  final semantics = tester.ensureSemantics();
  await expectLater(tester, meetsGuideline(androidTapTargetGuideline));
  await expectLater(tester, meetsGuideline(labeledTapTargetGuideline));
  await _expectContrast(tester);
  semantics.dispose();
}

/// The guideline takes the most frequent dark and light colour around a text. Thin letters have more
/// pixels of their soft edges than of themselves, and then the computer that draws them decides. So
/// it looks at large letters. Its limits stay those of the size that a person sees.
Future<void> _expectContrast(WidgetTester tester) async {
  final size = tester.view.physicalSize;
  final scale = tester.platformDispatcher.textScaleFactor;
  tester.view.physicalSize = Size(size.width * 2, size.height * 5);
  tester.platformDispatcher.textScaleFactorTestValue = 3;
  await tester.pump();
  // The guideline leaves out what is not on the screen.
  for (final part in tester.stateList<ScrollableState>(
    find.byType(Scrollable),
  )) {
    if (part.position.axis == Axis.vertical) {
      expect(part.position.maxScrollExtent, 0, reason: 'Not on the screen');
    }
  }
  await expectLater(tester, meetsGuideline(textContrastGuideline));
  tester.view.physicalSize = size;
  tester.platformDispatcher.textScaleFactorTestValue = scale;
  await tester.pump();
}

/// Searches the log and the stores of the phone for what may not be there (PLAN-07 section 3.12,
/// PLAN-08 section 3.11): the phone number, the code, the name, the tokens, and the data of events.
void expectNoLeak(
  PlayedPhone phone, {
  required List<String> lines,
  required List<String> secrets,
}) {
  final tokens = phone.server.allTokens;
  secrets = [...secrets, ...phone.channel.textsOfData];
  final log = lines.join('\n');
  for (final secret in [
    ...secrets,
    ...tokens,
    ?phone.secure.values[SecretKey.deviceId],
  ]) {
    expect(log, isNot(contains(secret)), reason: 'In the log of the phone');
  }
  for (final MapEntry(:key, :value) in phone.plain.values.entries) {
    for (final secret in [...secrets, ...tokens]) {
      expect(
        value,
        isNot(contains(secret)),
        reason: 'In the plain store as ${key.name}',
      );
    }
  }
  for (final MapEntry(:key, :value) in phone.secure.values.entries) {
    for (final secret in [...secrets, if (key != SecretKey.tokens) ...tokens]) {
      expect(
        value,
        isNot(contains(secret)),
        reason: 'In the secure store as ${key.name}',
      );
    }
  }
}
