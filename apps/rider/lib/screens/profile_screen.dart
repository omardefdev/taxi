import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:material_ui/material_ui.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_rider/components/name_form.dart';
import 'package:taxi_ui/taxi_ui.dart';

/// The way from the temporary home to the profile. PLAN-23 gives it a place in the real home.
class ProfilePart extends StatelessWidget {
  const ProfilePart({super.key});

  static const _place = '/profile';

  /// The screen behind the button, for the routes of the app.
  static final RouteBase route = GoRoute(
    path: _place,
    builder: (_, _) => const ProfileScreen(),
  );

  @override
  Widget build(BuildContext context) => OutlinedButton.icon(
    icon: const Icon(Icons.person_outline),
    label: Text(Texts.of(context).profile),
    onPressed: () => context.push(_place).ignore(),
  );
}

/// The name, the language, the sign-out, and the way to the deletion of the account (S-R-16).
class ProfileScreen extends ConsumerWidget {
  const ProfileScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final texts = Texts.of(context);
    ref.listen(languageProvider, (_, _) {
      // The words of a failure have the language of their request.
      if (ref.read(profileProvider).hasError) {
        ref.invalidate(profileProvider);
      }
    });
    return ScreenFrame(
      title: texts.profile,
      // The list below changes it.
      hasLanguageSwitch: false,
      children: [
        LoadedPart<AccountProfile>(
          value: ref.watch(profileProvider),
          onTryAgain: () => ref.invalidate(profileProvider),
          builder: (context, profile) => NameForm(
            name: profile.name ?? '',
            label: texts.saveName,
            onName: (name) async {
              await ref.read(profileProvider.notifier).changeName(name);
              if (context.mounted) {
                showShortMessage(context, texts.nameSaved);
              }
            },
          ),
        ),
        Semantics(
          header: true,
          child: Text(
            texts.language,
            style: Theme.of(context).textTheme.titleMedium,
          ),
        ),
        const LanguageList(),
        const SignOutButton(),
        const DeletionButton(),
      ],
    );
  }
}
