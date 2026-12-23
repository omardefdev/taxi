import 'package:flutter/services.dart';
import 'package:taxi_core/taxi_core.dart';

/// Turns every digit that a keyboard of the region writes into 0 to 9, and leaves everything else
/// out (C-01 BR-4).
final class DigitsFormatter extends TextInputFormatter {
  DigitsFormatter({required this.most, this.allowsPlus = false});

  /// How many characters fit.
  final int most;

  /// Whether a plus may stand at the beginning.
  final bool allowsPlus;

  @override
  TextEditingValue formatEditUpdate(
    TextEditingValue before,
    TextEditingValue after,
  ) {
    final cursor = after.selection.isValid
        ? after.selection.extentOffset
        : after.text.length;
    final text = _clean(after.text);
    return TextEditingValue(
      text: text,
      selection: TextSelection.collapsed(
        offset: _clean(after.text.substring(0, cursor)).length,
      ),
    );
  }

  String _clean(String typed) {
    final western = Digits.toWestern(typed);
    final digits = western.replaceAll(RegExp('[^0-9]'), '');
    final text = allowsPlus && western.trimLeft().startsWith('+')
        ? '+$digits'
        : digits;
    return text.length > most ? text.substring(0, most) : text;
  }
}
