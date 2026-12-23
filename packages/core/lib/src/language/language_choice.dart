import 'package:flutter/foundation.dart';
import 'package:taxi_core/src/language/app_language.dart';
import 'package:taxi_core/src/store/stores.dart';

/// The language of the app. The account holds it, and the phone keeps a copy for the time before the
/// sign-in (PLAN-07 section 3.7).
final class LanguageChoice {
  LanguageChoice(this._stores);

  final Stores _stores;
  final _current = ValueNotifier(AppLanguage.values.first);

  ValueListenable<AppLanguage> get current => _current;

  /// Whether somebody chose the language on this phone and the account does not know it yet.
  bool get isNotSent => _isNotSent;
  bool _isNotSent = false;

  /// How often somebody has chosen since the start. An answer that was asked for before the last
  /// choice does not undo it.
  int get choices => _choices;
  int _choices = 0;

  Future<void> load() async {
    _current.value =
        AppLanguage.ofCode(await _stores.read(PlainKey.language)) ??
        _current.value;
    _isNotSent = await _stores.read(PlainKey.languageNotSent) != null;
  }

  /// Somebody chose. The app changes at once.
  Future<void> choose(AppLanguage language) {
    _choices++;
    return _set(language, isNotSent: true);
  }

  /// The account has this language. A choice that it does not know yet wins over it.
  Future<void> takeFromAccount(AppLanguage language) =>
      _isNotSent ? Future.value() : _set(language, isNotSent: false);

  /// The account knows the choice now, unless there is a newer one.
  Future<void> markSent(AppLanguage language) => language == _current.value
      ? _set(language, isNotSent: false)
      : Future.value();

  /// The next person who signs in on this phone has a language of their own.
  Future<void> forgetNotSent() =>
      _isNotSent ? _set(_current.value, isNotSent: false) : Future.value();

  void close() => _current.dispose();

  Future<void> _set(AppLanguage language, {required bool isNotSent}) async {
    _current.value = language;
    _isNotSent = isNotSent;
    await _stores.write(PlainKey.language, language.code);
    await _stores.write(
      PlainKey.languageNotSent,
      isNotSent ? language.code : null,
    );
  }
}
