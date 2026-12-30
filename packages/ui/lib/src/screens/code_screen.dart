import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:material_ui/material_ui.dart';
import 'package:taxi_ui/src/components/code_entry.dart';
import 'package:taxi_ui/src/components/screen_frame.dart';
import 'package:taxi_ui/src/l10n/generated/texts.dart';
import 'package:taxi_ui/src/start/navigation.dart';
import 'package:taxi_ui/src/state/sign_in_flow.dart';

/// The second step of the sign-in: the code of the SMS (S-R-02, S-D-01).
class CodeScreen extends ConsumerWidget {
  const CodeScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final texts = Texts.of(context);
    final sent = ref.watch(signInProvider);
    if (sent == null) {
      // The sign-in is over, and the next screen is on its way.
      return const Scaffold();
    }
    final flow = ref.read(signInProvider.notifier);
    return ScreenFrame(
      title: texts.verificationCode,
      children: [
        CodeEntry(
          sent: sent,
          label: texts.signIn,
          onCode: flow.verify,
          onNewCode: () => flow.sendCode(sent.phone),
        ),
        TextButton(
          onPressed: () => context.go(Places.signIn),
          child: Text(texts.changeNumber),
        ),
      ],
    );
  }
}
