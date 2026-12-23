import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:material_ui/material_ui.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_ui/src/components/failure_notice.dart';
import 'package:taxi_ui/src/components/main_button.dart';
import 'package:taxi_ui/src/components/notice.dart';
import 'package:taxi_ui/src/components/phone_field.dart';
import 'package:taxi_ui/src/components/screen_frame.dart';
import 'package:taxi_ui/src/l10n/generated/texts.dart';
import 'package:taxi_ui/src/language/direction_of_text.dart';
import 'package:taxi_ui/src/start/navigation.dart';
import 'package:taxi_ui/src/state/providers.dart';
import 'package:taxi_ui/src/state/sending.dart';
import 'package:taxi_ui/src/state/sign_in_flow.dart';

/// The first step of the sign-in: the phone number (S-R-02, S-D-01).
class PhoneScreen extends ConsumerStatefulWidget {
  const PhoneScreen({super.key});

  @override
  ConsumerState<PhoneScreen> createState() => _PhoneScreenState();
}

class _PhoneScreenState extends ConsumerState<PhoneScreen> with Sending {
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
    await send(() async {
      await ref.read(signInProvider.notifier).sendCode(phone);
      if (mounted) {
        context.go(Places.code);
      }
    });
  }

  @override
  Widget build(BuildContext context) {
    forgetFailureWithLanguage();
    final texts = Texts.of(context);
    final session = ref.watch(sessionProvider);
    final prefix = ref.watch(settingsProvider).of(Settings.phonePrefix);
    return ScreenFrame(
      title: texts.signIn,
      children: [
        if (session case SignedOut(sessionEnded: true))
          Notice(title: texts.sessionEnded, text: texts.sessionEndedText),
        Text(texts.phoneNumberText),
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
