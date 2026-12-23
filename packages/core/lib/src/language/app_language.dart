import 'package:taxi_core/src/client/taxi_client.dart';

/// The languages of both apps. The first one is the language of an app in which nobody has chosen
/// yet, whatever the language of the phone (C-01 BR-1).
enum AppLanguage {
  arabic(Language.ar),
  english(Language.en);

  const AppLanguage(this.inInterface);

  /// Null for a language that this version of the app does not know.
  static AppLanguage? of(Language language) =>
      values.where((known) => known.inInterface == language).firstOrNull;

  static AppLanguage? ofCode(String? code) =>
      values.where((known) => known.code == code).firstOrNull;

  /// The value in the interface (conventions, section 4).
  final Language inInterface;

  String get code => inInterface.value;
}
