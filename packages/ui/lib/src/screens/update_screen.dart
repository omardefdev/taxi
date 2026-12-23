import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:material_ui/material_ui.dart';
import 'package:taxi_ui/src/components/help_button.dart';
import 'package:taxi_ui/src/components/main_button.dart';
import 'package:taxi_ui/src/components/screen_frame.dart';
import 'package:taxi_ui/src/components/short_message.dart';
import 'package:taxi_ui/src/l10n/generated/texts.dart';
import 'package:taxi_ui/src/language/direction_of_text.dart';
import 'package:taxi_ui/src/state/providers.dart';

/// The app is older than the server allows (S-R-18, C-12/AC-2).
class UpdateScreen extends ConsumerWidget {
  const UpdateScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final texts = Texts.of(context);
    final settings = ref.watch(settingsProvider);
    final address = settings.downloadAddress;
    return ScreenFrame(
      title: texts.updateApp,
      children: [
        Text(texts.updateText('${settings.minimumVersion}')),
        if (address == null)
          Text(texts.updateWithoutAddress)
        else
          MainButton(
            label: texts.download,
            onPressed: () async {
              if (!await ref.read(linksProvider).open(address) &&
                  context.mounted) {
                showShortMessage(
                  context,
                  texts.openAddress(DirectionOfText.leftToRight('$address')),
                );
              }
            },
          ),
        const HelpButton(),
      ],
    );
  }
}
