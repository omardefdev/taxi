import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_ui/src/l10n/generated/texts.dart';
import 'package:taxi_ui/src/language/direction_of_text.dart';

/// An amount with the name of its currency (C-01/BR-6), as `1,250,000 ليرة سورية`. A whole amount has no
/// decimals, and another one has two. It is made from its text digit by digit, and never through a float.
String amountText(Texts texts, Money money) {
  final isNegative = money.amount.startsWith('-');
  final [whole, ...rest] = money.amount
      .substring(isNegative ? 1 : 0)
      .split('.');
  final decimals = rest.join().padRight(2, '0');
  final isWhole = decimals.codeUnits.every((digit) => digit == _zero);
  final number = [
    if (isNegative) '-',
    for (var index = 0; index < whole.length; index++) ...[
      if (index > 0 && (whole.length - index) % 3 == 0) ',',
      whole[index],
    ],
    if (!isWhole) '.$decimals',
  ].join();
  // A sign in front of a number would stand behind it in an Arabic text.
  final shown = isNegative ? DirectionOfText.leftToRight(number) : number;
  return switch (money.currency) {
    // The number decides the word after it alone. One with decimals has the general form.
    Currencies.syrianPound => texts.syrianPounds(
      isWhole ? int.parse(whole) : 0,
      shown,
    ),
    final code => texts.otherCurrency(shown, DirectionOfText.leftToRight(code)),
  };
}

final int _zero = '0'.codeUnitAt(0);

/// A distance: metres below one kilometre, and kilometres with one decimal from there on.
String distanceText(Texts texts, int metres) {
  if (metres < 1000) {
    return texts.metres('$metres');
  }
  final tenths = (metres + 50) ~/ 100;
  return texts.kilometres('${tenths ~/ 10}.${tenths % 10}');
}

/// The duration of a route: whole minutes, and one at least. A part of a minute counts as a whole one.
String durationText(Texts texts, int seconds) =>
    texts.minutes(seconds <= 60 ? 1 : (seconds + 59) ~/ 60);
