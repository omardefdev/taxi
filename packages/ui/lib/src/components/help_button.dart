import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:material_ui/material_ui.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_ui/src/components/call_button.dart';
import 'package:taxi_ui/src/l10n/generated/texts.dart';
import 'package:taxi_ui/src/state/providers.dart';

/// Calls the support through the dialer. It is hidden while the server names no number (C-12 BR-9).
class HelpButton extends ConsumerWidget {
  const HelpButton({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final phone = ref.watch(settingsProvider).of(Settings.supportPhone);
    return phone.isEmpty
        ? const SizedBox.shrink()
        : CallButton(phone: phone, label: Texts.of(context).help);
  }
}
