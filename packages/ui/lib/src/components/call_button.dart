import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:material_ui/material_ui.dart';
import 'package:taxi_ui/src/components/short_message.dart';
import 'package:taxi_ui/src/l10n/generated/texts.dart';
import 'package:taxi_ui/src/language/direction_of_text.dart';
import 'package:taxi_ui/src/state/providers.dart';

/// Opens the phone app with a number. The system connects no call. On a phone without a phone app a short message
/// names the number, and no other place of a screen does.
class CallButton extends ConsumerWidget {
  const CallButton({
    required this.phone,
    required this.label,
    this.isMain = false,
    super.key,
  });

  final String phone;
  final String label;

  /// Whether it is the first thing to do on its screen.
  final bool isMain;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final texts = Texts.of(context);
    Future<void> call() async {
      if (!await ref.read(linksProvider).dial(phone) && context.mounted) {
        showShortMessage(
          context,
          texts.callNumber(DirectionOfText.leftToRight(phone)),
        );
      }
    }

    const icon = Icon(Icons.call);
    return isMain
        ? FilledButton.icon(icon: icon, label: Text(label), onPressed: call)
        : OutlinedButton.icon(icon: icon, label: Text(label), onPressed: call);
  }
}
