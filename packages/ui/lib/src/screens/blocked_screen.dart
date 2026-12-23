import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:material_ui/material_ui.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_ui/src/components/help_button.dart';
import 'package:taxi_ui/src/components/screen_frame.dart';
import 'package:taxi_ui/src/l10n/generated/texts.dart';
import 'package:taxi_ui/src/state/providers.dart';

/// The account may not use the service. PLAN-22 adds the deletion of the account.
class BlockedScreen extends ConsumerWidget {
  const BlockedScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final session = ref.watch(sessionProvider);
    if (session is! AccountBlocked) {
      return const Scaffold();
    }
    return ScreenFrame(
      title: session.title,
      hasLanguageSwitch: false,
      children: [
        Text(session.detail),
        const HelpButton(),
        TextButton(
          onPressed: ref.read(coreProvider).leaveBlockedAccount,
          child: Text(Texts.of(context).otherNumber),
        ),
      ],
    );
  }
}
