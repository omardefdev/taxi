import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:material_ui/material_ui.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_ui/src/components/failure_notice.dart';
import 'package:taxi_ui/src/components/main_button.dart';
import 'package:taxi_ui/src/components/phone_field.dart';
import 'package:taxi_ui/src/l10n/generated/texts.dart';
import 'package:taxi_ui/src/language/direction_of_text.dart';
import 'package:taxi_ui/src/state/providers.dart';
import 'package:taxi_ui/src/state/sending.dart';
import 'package:taxi_ui/src/theme/taxi_theme.dart';

/// Asks for a phone number, and for a code by SMS to it.
class PhoneForm extends ConsumerStatefulWidget {
  const PhoneForm({required this.onPhone, super.key});

  /// Sends the code.
  final Future<void> Function(PhoneNumber phone) onPhone;

  @override
  ConsumerState<PhoneForm> createState() => _PhoneFormState();
}

class _PhoneFormState extends ConsumerState<PhoneForm> with Sending {
  final _typed = TextEditingController();
  bool _isWrong = false;

  @override
  void dispose() {
    _typed.dispose();
    super.dispose();
  }

  /// What was said about the number before does not hold for another one.
  void _changed() => setState(() {
    _isWrong = false;
    failure = null;
  });

  Future<void> _send() async {
    final prefix = ref.read(settingsProvider).of(Settings.phonePrefix);
    final phone = PhoneNumber.tryParse(_typed.text, prefix: prefix);
    if (phone == null) {
      setState(() => _isWrong = true);
      return;
    }
    await send(() => widget.onPhone(phone));
  }

  @override
  Widget build(BuildContext context) {
    forgetFailureWithLanguage();
    final texts = Texts.of(context);
    final prefix = ref.watch(settingsProvider).of(Settings.phonePrefix);
    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      spacing: Gaps.medium,
      children: [
        PhoneField(
          controller: _typed,
          isEnabled: !isSending,
          onChanged: _changed,
          onDone: _send,
          error: _isWrong
              ? texts.phoneNumberWrong(
                  DirectionOfText.leftToRight(PhoneNumber.example(prefix)),
                )
              : null,
        ),
        if (failure case final failure?) FailureNotice(failure),
        MainButton(
          label: texts.sendCode,
          isBusy: isSending,
          onPressed: _typed.text.isEmpty ? null : _send,
        ),
      ],
    );
  }
}
