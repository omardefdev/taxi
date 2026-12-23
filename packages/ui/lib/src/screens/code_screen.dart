import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:material_ui/material_ui.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_ui/src/components/code_field.dart';
import 'package:taxi_ui/src/components/countdown.dart';
import 'package:taxi_ui/src/components/failure_notice.dart';
import 'package:taxi_ui/src/components/main_button.dart';
import 'package:taxi_ui/src/components/notice.dart';
import 'package:taxi_ui/src/components/screen_frame.dart';
import 'package:taxi_ui/src/l10n/generated/texts.dart';
import 'package:taxi_ui/src/language/direction_of_text.dart';
import 'package:taxi_ui/src/language/time_text.dart';
import 'package:taxi_ui/src/start/navigation.dart';
import 'package:taxi_ui/src/state/providers.dart';
import 'package:taxi_ui/src/state/sending.dart';
import 'package:taxi_ui/src/state/sign_in_flow.dart';
import 'package:taxi_ui/src/theme/taxi_theme.dart';

/// The second step of the sign-in: the code of the SMS (S-R-02, S-D-01).
class CodeScreen extends ConsumerStatefulWidget {
  const CodeScreen({super.key});

  @override
  ConsumerState<CodeScreen> createState() => _CodeScreenState();
}

class _CodeScreenState extends ConsumerState<CodeScreen> with Sending {
  final _typed = TextEditingController();

  @override
  void initState() {
    super.initState();
    _typed.addListener(() => setState(() {}));
  }

  @override
  void dispose() {
    _typed.dispose();
    super.dispose();
  }

  Future<void> _verify() async {
    if (_typed.text.length != _length) {
      return;
    }
    final code = _typed.text;
    await send(() => ref.read(signInProvider.notifier).verify(code));
    if (mounted && failure is Refusal) {
      _typed.clear();
    }
  }

  Future<void> _sendNewCode(PhoneNumber phone) => send(() async {
    await ref.read(signInProvider.notifier).sendCode(phone);
    _typed.clear();
  });

  int get _length => ref.read(settingsProvider).of(Settings.codeLength);

  @override
  Widget build(BuildContext context) {
    forgetFailureWithLanguage();
    final texts = Texts.of(context);
    final length = ref.watch(settingsProvider).of(Settings.codeLength);
    final sent = ref.watch(signInProvider);
    if (sent == null) {
      // The sign-in is over, and the next screen is on its way.
      return const Scaffold();
    }
    return Countdown(
      until: sent.endsAt,
      builder: (context, left) {
        final hasEnded = sent.hasEnded || left == Duration.zero;
        return ScreenFrame(
          title: texts.verificationCode,
          children: [
            Text(
              texts.codeSentTo(DirectionOfText.leftToRight(sent.phone.e164)),
            ),
            CodeField(
              controller: _typed,
              length: length,
              isEnabled: !hasEnded && !isSending,
              onDone: _verify,
            ),
            if (!hasEnded) Text(texts.timeLeft(timeText(left))),
            if (failure case final failure? when !_isCodeEnded(failure))
              FailureNotice(failure),
            if (sent.attemptsLeft case final attempts? when !hasEnded)
              Text(texts.attemptsLeft(attempts)),
            if (hasEnded) ...[
              Countdown(
                until: sent.newCodeAt,
                builder: (context, pause) => Column(
                  crossAxisAlignment: CrossAxisAlignment.stretch,
                  spacing: Gaps.medium,
                  children: [
                    // The time stands here and not on the button, whose text is pale as long as it
                    // cannot be pressed.
                    Notice(
                      title: texts.codeEnded,
                      text: pause == Duration.zero
                          ? texts.codeEndedText
                          : texts.newCodeIn(timeText(pause)),
                      icon: Icons.timer_off_outlined,
                    ),
                    MainButton(
                      label: texts.newCode,
                      isBusy: isSending,
                      onPressed: pause == Duration.zero
                          ? () => _sendNewCode(sent.phone)
                          : null,
                    ),
                  ],
                ),
              ),
            ] else
              MainButton(
                label: texts.signIn,
                isBusy: isSending,
                onPressed: _typed.text.length == length ? _verify : null,
              ),
            TextButton(
              onPressed: () => context.go(Places.signIn),
              child: Text(texts.changeNumber),
            ),
          ],
        );
      },
    );
  }

  /// The notice of an ended code says the same already.
  static bool _isCodeEnded(ApiFailure failure) =>
      failure is Refusal && failure.code == ErrorCodes.codeExpired;
}
