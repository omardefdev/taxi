import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:material_ui/material_ui.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_ui/src/components/connection_notice.dart';
import 'package:taxi_ui/src/components/help_button.dart';
import 'package:taxi_ui/src/components/screen_frame.dart';
import 'package:taxi_ui/src/components/turning_icon.dart';
import 'package:taxi_ui/src/l10n/generated/texts.dart';
import 'package:taxi_ui/src/language/direction_of_text.dart';
import 'package:taxi_ui/src/state/providers.dart';

/// The home of both apps until PLAN-23 and PLAN-27 bring the real ones.
class TemporaryHomeScreen extends ConsumerWidget {
  const TemporaryHomeScreen({this.parts = const [], super.key});

  /// What one app shows here of its own.
  final List<Widget> parts;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final texts = Texts.of(context);
    final profile = ref.watch(profileProvider);
    ref.listen(languageProvider, (_, _) {
      // The words of a failure have the language of their request.
      if (ref.read(profileProvider).hasError) {
        ref.invalidate(profileProvider);
      }
    });
    return ScreenFrame(
      title: switch (profile.value?.name) {
        final name? => texts.hello(DirectionOfText.own(name)),
        null => texts.welcome,
      },
      children: [
        if (ref.watch(isChannelLateProvider)) const ConnectionNotice(),
        LoadedPart<AccountProfile>(
          value: profile,
          // It stands right below.
          hasHelp: false,
          onTryAgain: () => ref.invalidate(profileProvider),
          builder: (context, _) => Text(texts.homeText),
        ),
        ...parts,
        const HelpButton(),
        OutlinedButton.icon(
          icon: const TurningIcon(Icons.logout),
          label: Text(texts.signOut),
          onPressed: () => ref.read(coreProvider).account.signOut().ignore(),
        ),
      ],
    );
  }
}
