import 'package:taxi_core/src/account/digits.dart';

/// The phone number of a person, in the form E.164. It has no text form, so that no line of a log can
/// hold it by accident.
final class PhoneNumber {
  const PhoneNumber._(this.e164);

  /// Reads `+963944123456` or `0944123456`, also with Arabic-Indic digits (F-01 BR-1). Null when it is
  /// no number that may sign in.
  static PhoneNumber? tryParse(String typed, {required String prefix}) {
    final text = Digits.toWestern(typed).trim();
    final whole = text.startsWith('0') && text.length == _nationalDigits + 1
        ? '$_country${text.substring(1)}'
        : text;
    return whole.startsWith(prefix) && _form.hasMatch(whole)
        ? PhoneNumber._(whole)
        : null;
  }

  /// A number of this beginning in the local form, for a sentence that explains it.
  static String example(String prefix) =>
      '0${prefix.substring(_country.length)}12345678'.substring(
        0,
        _nationalDigits + 1,
      );

  static const _country = '+963';
  static const _nationalDigits = 9;
  static final _form = RegExp(r'^\+963[0-9]{9}$');

  final String e164;
}
