import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:material_ui/material_ui.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_ui/src/components/notice.dart';
import 'package:taxi_ui/src/components/phone_form.dart';
import 'package:taxi_ui/src/components/screen_frame.dart';
import 'package:taxi_ui/src/l10n/generated/texts.dart';
import 'package:taxi_ui/src/start/navigation.dart';
import 'package:taxi_ui/src/state/providers.dart';
import 'package:taxi_ui/src/state/sign_in_flow.dart';

/// The first step of the sign-in: the phone number (S-R-02, S-D-01).
class PhoneScreen extends ConsumerWidget {
  const PhoneScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final texts = Texts.of(context);
    return ScreenFrame(
      title: texts.signIn,
      children: [
        ...switch (ref.watch(sessionProvider)) {
          SignedOut(accountDeleted: true) => [
            Notice(
              title: texts.accountDeleted,
              text: texts.accountDeletedText,
              icon: Icons.check_circle_outline,
            ),
          ],
          SignedOut(sessionEnded: true) => [
            Notice(title: texts.sessionEnded, text: texts.sessionEndedText),
          ],
          _ => const [],
        },
        Text(texts.phoneNumberText),
        PhoneForm(
          onPhone: (phone) async {
            await ref.read(signInProvider.notifier).sendCode(phone);
            if (context.mounted) {
              context.go(Places.code);
            }
          },
        ),
      ],
    );
  }
}
