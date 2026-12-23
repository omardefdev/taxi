import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:material_ui/material_ui.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_ui/src/l10n/generated/texts.dart';
import 'package:taxi_ui/src/state/providers.dart';
import 'package:taxi_ui/src/theme/taxi_theme.dart';

/// Every language is named in itself, so that its reader finds it.
String nameOfLanguage(Texts texts, AppLanguage language) => switch (language) {
  AppLanguage.arabic => texts.arabic,
  AppLanguage.english => texts.english,
};

/// Changes to the other language. It stands at the end of the bar of a screen.
class LanguageSwitch extends ConsumerWidget {
  const LanguageSwitch({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final texts = Texts.of(context);
    final other = AppLanguage.values.firstWhere(
      (language) => language != ref.watch(languageProvider),
    );
    final name = nameOfLanguage(texts, other);
    return Semantics(
      label: '${texts.language}: $name',
      button: true,
      excludeSemantics: true,
      onTap: () => _choose(ref, other),
      child: TextButton.icon(
        icon: const Icon(Icons.language),
        label: Text(name),
        onPressed: () => _choose(ref, other),
      ),
    );
  }
}

/// Both languages with a mark at the one that holds, for the first screen of an app.
class LanguageList extends ConsumerWidget {
  const LanguageList({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final texts = Texts.of(context);
    final colors = Theme.of(context).colorScheme;
    final chosen = ref.watch(languageProvider);
    return Column(
      children: [
        for (final language in AppLanguage.values)
          Padding(
            padding: const EdgeInsetsDirectional.only(bottom: Gaps.small),
            child: Semantics(
              inMutuallyExclusiveGroup: true,
              checked: language == chosen,
              child: ListTile(
                title: Text(nameOfLanguage(texts, language)),
                tileColor: language == chosen
                    ? colors.secondaryContainer
                    : colors.surfaceContainerHigh,
                trailing: Icon(
                  language == chosen
                      ? Icons.radio_button_checked
                      : Icons.radio_button_unchecked,
                ),
                // Also a tap on the one that holds is a choice, and the account learns of it.
                onTap: () => _choose(ref, language),
              ),
            ),
          ),
      ],
    );
  }
}

void _choose(WidgetRef ref, AppLanguage language) =>
    ref.read(coreProvider).account.chooseLanguage(language).ignore();
