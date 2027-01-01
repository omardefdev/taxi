import 'package:flutter/widgets.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_ui/taxi_ui.dart';

/// AC-24-d: the numbers of both apps in both languages (PLAN-24 section 3.2).
void main() {
  final arabic = lookupTexts(const Locale('ar'));
  final english = lookupTexts(const Locale('en'));

  /// Each case in Arabic and in English.
  void check<T>(
    List<(T, String, String)> cases,
    String Function(Texts texts, T value) write,
  ) {
    for (final (value, inArabic, inEnglish) in cases) {
      expect(write(arabic, value), inArabic, reason: '$value');
      expect(write(english, value), inEnglish, reason: '$value');
      // Western digits alone, in both languages (C-01/BR-4).
      expect(write(arabic, value), isNot(matches(RegExp('[٠-٩۰-۹]'))));
    }
  }

  test('an amount has its digits in groups and the name of its currency', () {
    check<String>(
      const [
        ('25000.00', '25,000 ليرة سورية', '25,000 Syrian pounds'),
        ('380', '380 ليرة سورية', '380 Syrian pounds'),
        ('1000.00', '1,000 ليرة سورية', '1,000 Syrian pounds'),
        ('5.00', '5 ليرات سورية', '5 Syrian pounds'),
        ('103.00', '103 ليرات سورية', '103 Syrian pounds'),
        ('1.00', '1 ليرة سورية', '1 Syrian pound'),
        ('0.00', '0 ليرة سورية', '0 Syrian pounds'),
        // With decimals, and then always two.
        ('41250.50', '41,250.50 ليرة سورية', '41,250.50 Syrian pounds'),
        ('5.5', '5.50 ليرة سورية', '5.50 Syrian pounds'),
        ('0.05', '0.05 ليرة سورية', '0.05 Syrian pounds'),
        // The longest one that the server writes has 18 digits, more than a float holds.
        (
          '9999999999999999.99',
          '9,999,999,999,999,999.99 ليرة سورية',
          '9,999,999,999,999,999.99 Syrian pounds',
        ),
        (
          '9007199254740993.00',
          '9,007,199,254,740,993 ليرة سورية',
          '9,007,199,254,740,993 Syrian pounds',
        ),
        // The sign stays in front of its number in an Arabic text too.
        (
          '-1500.00',
          '\u2066-1,500\u2069 ليرة سورية',
          '\u2066-1,500\u2069 Syrian pounds',
        ),
      ],
      (texts, amount) =>
          amountText(texts, Money(amount: amount, currency: 'SYP')),
    );
  });

  test('a currency without a name has its code', () {
    for (final texts in [arabic, english]) {
      expect(
        amountText(texts, const Money(amount: '1234.50', currency: 'XTS')),
        '1,234.50 \u2066XTS\u2069',
      );
    }
  });

  test('a distance is in metres, and from one kilometre on in kilometres', () {
    check<int>(const [
      (0, '0 م', '0 m'),
      (850, '850 م', '850 m'),
      (999, '999 م', '999 m'),
      (1000, '1.0 كم', '1.0 km'),
      (1049, '1.0 كم', '1.0 km'),
      (1050, '1.1 كم', '1.1 km'),
      (4385, '4.4 كم', '4.4 km'),
      (9960, '10.0 كم', '10.0 km'),
      (123456, '123.5 كم', '123.5 km'),
    ], distanceText);
  });

  test('a duration has whole minutes, and one at least', () {
    check<int>(const [
      (0, 'دقيقة واحدة', '1 min'),
      (1, 'دقيقة واحدة', '1 min'),
      (60, 'دقيقة واحدة', '1 min'),
      (61, 'دقيقتان', '2 min'),
      (180, '3 دقائق', '3 min'),
      (540, '9 دقائق', '9 min'),
      (660, '11 دقيقة', '11 min'),
      (3600, '60 دقيقة', '60 min'),
      (4500, '75 دقيقة', '75 min'),
      (6000, '100 دقيقة', '100 min'),
      (6180, '103 دقائق', '103 min'),
    ], durationText);
  });

  test('a capacity has the word for its number', () {
    check<int>(const [
      (1, 'راكب واحد', '1 passenger'),
      (2, 'راكبان', '2 passengers'),
      (3, '3 ركاب', '3 passengers'),
      (4, '4 ركاب', '4 passengers'),
      (11, '11 راكباً', '11 passengers'),
      (60, '60 راكباً', '60 passengers'),
      (100, '100 راكب', '100 passengers'),
    ], (texts, capacity) => texts.passengers(capacity));
  });
}
