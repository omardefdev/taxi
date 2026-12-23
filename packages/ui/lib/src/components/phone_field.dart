import 'package:material_ui/material_ui.dart';
import 'package:taxi_ui/src/components/digits_formatter.dart';
import 'package:taxi_ui/src/l10n/generated/texts.dart';

/// The field of a phone number. It is written from left to right in both languages, and neither the
/// phone nor its keyboard completes it, suggests one or learns it (C-11 BR-10).
class PhoneField extends StatelessWidget {
  const PhoneField({
    required this.controller,
    required this.onChanged,
    required this.onDone,
    this.error,
    this.isEnabled = true,
    super.key,
  });

  final TextEditingController controller;
  final VoidCallback onChanged;
  final VoidCallback onDone;
  final String? error;
  final bool isEnabled;

  /// `+963` and nine digits.
  static const _most = 13;

  @override
  Widget build(BuildContext context) => TextField(
    controller: controller,
    enabled: isEnabled,
    textDirection: TextDirection.ltr,
    keyboardType: TextInputType.phone,
    textInputAction: TextInputAction.done,
    inputFormatters: [DigitsFormatter(most: _most, allowsPlus: true)],
    autofillHints: null,
    autocorrect: false,
    enableSuggestions: false,
    enableIMEPersonalizedLearning: false,
    onChanged: (_) => onChanged(),
    onSubmitted: (_) => onDone(),
    decoration: InputDecoration(
      labelText: Texts.of(context).phoneNumber,
      errorText: error,
    ),
  );
}
