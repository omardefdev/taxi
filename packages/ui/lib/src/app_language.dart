import 'dart:ui' show TextDirection;

/// The languages of both apps. The first one is the language of an app that has
/// no choice of the user yet.
enum AppLanguage {
  arabic('ar', TextDirection.rtl),
  english('en', TextDirection.ltr);

  const AppLanguage(this.code, this.textDirection);

  /// The code in the interfaces (docs/spec/02-conventions.md, section 4).
  final String code;

  final TextDirection textDirection;
}
