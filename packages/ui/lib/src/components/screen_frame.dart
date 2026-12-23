import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:material_ui/material_ui.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_ui/src/components/failure_notice.dart';
import 'package:taxi_ui/src/components/language_switch.dart';
import 'package:taxi_ui/src/l10n/generated/texts.dart';
import 'package:taxi_ui/src/state/providers.dart';
import 'package:taxi_ui/src/theme/taxi_theme.dart';

/// What every screen of this plan has in common: the bar with the name of the app and the switch of
/// the language, the title, and a content that scrolls when it is longer than the phone.
class ScreenFrame extends ConsumerWidget {
  const ScreenFrame({
    required this.title,
    required this.children,
    this.hasLanguageSwitch = true,
    super.key,
  });

  final String title;

  /// One below the other, with the same distance.
  final List<Widget> children;

  /// A screen with the words of the server has none: they stay in their language.
  final bool hasLanguageSwitch;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final texts = Texts.of(context);
    return Scaffold(
      appBar: AppBar(
        title: Text(switch (ref.watch(coreProvider).app) {
          AppKind.rider => texts.appOfRider,
          AppKind.driver => texts.appOfDriver,
        }),
        actions: [if (hasLanguageSwitch) const LanguageSwitch()],
      ),
      body: ScreenBody(title: title, children: children),
    );
  }
}

/// The content of a screen without its bar.
class ScreenBody extends StatelessWidget {
  const ScreenBody({required this.title, required this.children, super.key});

  final String title;
  final List<Widget> children;

  @override
  Widget build(BuildContext context) => SafeArea(
    child: Align(
      alignment: AlignmentDirectional.topCenter,
      child: SingleChildScrollView(
        padding: const EdgeInsetsDirectional.all(Gaps.large),
        child: ConstrainedBox(
          constraints: const BoxConstraints(maxWidth: Sizes.form),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.stretch,
            spacing: Gaps.medium,
            children: [
              Semantics(
                header: true,
                child: Text(
                  title,
                  style: Theme.of(context).textTheme.headlineMedium,
                ),
              ),
              ...children,
            ],
          ),
        ),
      ),
    ),
  );
}

/// The states of something that a screen loads: loading, error and offline, and then the content.
class LoadedPart<T> extends StatelessWidget {
  const LoadedPart({
    required this.value,
    required this.onTryAgain,
    required this.builder,
    this.hasHelp = true,
    super.key,
  });

  final AsyncValue<T> value;
  final VoidCallback onTryAgain;
  final Widget Function(BuildContext context, T content) builder;

  /// Whether a failure may offer the help.
  final bool hasHelp;

  @override
  Widget build(BuildContext context) => switch (value) {
    AsyncValue(hasValue: true, :final value) => builder(context, value as T),
    AsyncValue(isLoading: false, :final error?) => FailureNotice(
      error,
      onTryAgain: onTryAgain,
      hasHelp: hasHelp,
    ),
    _ => Center(
      child: Padding(
        padding: const EdgeInsetsDirectional.all(Gaps.large),
        child: CircularProgressIndicator(
          semanticsLabel: Texts.of(context).loading,
        ),
      ),
    ),
  };
}
