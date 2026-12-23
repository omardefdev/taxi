import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:material_ui/material_ui.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_ui/src/components/short_message.dart';
import 'package:taxi_ui/src/l10n/generated/texts.dart';
import 'package:taxi_ui/src/language/direction_of_text.dart';
import 'package:taxi_ui/src/state/providers.dart';

/// Calls the support through the dialer. It is hidden while the server names no number (C-12 BR-9).
class HelpButton extends ConsumerWidget {
  const HelpButton({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final phone = ref.watch(settingsProvider).of(Settings.supportPhone);
    if (phone.isEmpty) {
      return const SizedBox.shrink();
    }
    final texts = Texts.of(context);
    return OutlinedButton.icon(
      icon: const Icon(Icons.call),
      label: Text(texts.help),
      onPressed: () async {
        if (!await ref.read(linksProvider).dial(phone) && context.mounted) {
          showShortMessage(
            context,
            texts.callNumber(DirectionOfText.leftToRight(phone)),
          );
        }
      },
    );
  }
}
