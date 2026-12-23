/// Keeps a part of a text in its own direction inside a sentence of the other one. The signs are the
/// isolates of Unicode, and nobody sees or hears them.
abstract final class DirectionOfText {
  /// A phone number, an address or a code: always from left to right (C-01 BR-2).
  static String leftToRight(String text) => '\u2066$text\u2069';

  /// A name: in the direction of its first letter.
  static String own(String text) => '\u2068$text\u2069';
}
