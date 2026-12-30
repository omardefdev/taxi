import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:material_ui/material_ui.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_ui/src/components/code_field.dart';
import 'package:taxi_ui/src/components/countdown.dart';
import 'package:taxi_ui/src/components/failure_notice.dart';
import 'package:taxi_ui/src/components/main_button.dart';
import 'package:taxi_ui/src/components/notice.dart';
import 'package:taxi_ui/src/l10n/generated/texts.dart';
import 'package:taxi_ui/src/language/direction_of_text.dart';
import 'package:taxi_ui/src/language/time_text.dart';
import 'package:taxi_ui/src/state/code_flow.dart';
import 'package:taxi_ui/src/state/providers.dart';
import 'package:taxi_ui/src/state/sending.dart';
import 'package:taxi_ui/src/theme/taxi_theme.dart';

/// The code of an SMS with its time and its attempts, the button that uses it, and the new code after
/// it has ended.
class CodeEntry extends ConsumerStatefulWidget {
  const CodeEntry({
    required this.sent,
    required this.label,
    required this.onCode,
    required this.onNewCode,
    super.key,
  });

  final SentCode sent;

  /// What the button does with the code.
  final String label;
  final Future<void> Function(String code) onCode;
  final Future<void> Function() onNewCode;

  @override
  ConsumerState<CodeEntry> createState() => _CodeEntryState();
}

class _CodeEntryState extends ConsumerState<CodeEntry> with Sending {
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
    if (_typed.text.length !=
        ref.read(settingsProvider).of(Settings.codeLength)) {
      return;
    }
    final code = _typed.text;
    await send(() => widget.onCode(code));
    if (mounted && failure is Refusal) {
      _typed.clear();
    }
  }

  Future<void> _sendNewCode() => send(() async {
    await widget.onNewCode();
    if (mounted) {
      _typed.clear();
    }
  });

  @override
  Widget build(BuildContext context) {
    forgetFailureWithLanguage();
    final texts = Texts.of(context);
    final length = ref.watch(settingsProvider).of(Settings.codeLength);
    final sent = widget.sent;
    return Countdown(
      until: sent.endsAt,
      builder: (context, left) {
        final hasEnded = sent.hasEnded || left == Duration.zero;
        return Column(
          crossAxisAlignment: CrossAxisAlignment.stretch,
          spacing: Gaps.medium,
          children: [
            Text(switch (sent.phone) {
              final phone? => texts.codeSentTo(
                DirectionOfText.leftToRight(phone.e164),
              ),
              null => texts.codeSentToAccount,
            }),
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
            if (hasEnded)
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
                      onPressed: pause == Duration.zero ? _sendNewCode : null,
                    ),
                  ],
                ),
              )
            else
              MainButton(
                label: widget.label,
                isBusy: isSending,
                onPressed: _typed.text.length == length ? _verify : null,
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
