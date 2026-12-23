import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:material_ui/material_ui.dart';
import 'package:taxi_ui/taxi_ui.dart';

/// The first screen on a new phone: the choice of the language (S-R-01).
class WelcomeScreen extends ConsumerWidget {
  const WelcomeScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final texts = Texts.of(context);
    return ScreenFrame(
      title: texts.welcome,
      hasLanguageSwitch: false,
      children: [
        Text(texts.chooseLanguage),
        const LanguageList(),
        MainButton(
          label: texts.goOn,
          // Without a tap on a language nobody has chosen one, and the one of the account holds
          // after the sign-in (F-01/AC-11).
          onPressed: () => ref.read(coreProvider).passWelcome().ignore(),
        ),
      ],
    );
  }
}
