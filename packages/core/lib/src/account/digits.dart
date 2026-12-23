/// The digits of a number that a person typed (C-01 BR-4).
abstract final class Digits {
  /// Turns the Arabic-Indic digits, and the form that Persian keyboards have, into 0 to 9.
  static String toWestern(String text) => String.fromCharCodes([
    for (final sign in text.runes)
      switch (sign) {
        >= 0x0660 && <= 0x0669 => sign - 0x0660 + 0x30,
        >= 0x06F0 && <= 0x06F9 => sign - 0x06F0 + 0x30,
        _ => sign,
      },
  ]);
}
