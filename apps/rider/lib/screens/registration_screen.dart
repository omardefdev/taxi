import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:material_ui/material_ui.dart';
import 'package:taxi_rider/components/name_form.dart';
import 'package:taxi_rider/screens/document_screen.dart';
import 'package:taxi_rider/state/registration_flow.dart';
import 'package:taxi_ui/taxi_ui.dart';

/// The registration of a new rider: the name (S-R-03), then each document that is not accepted yet
/// (S-R-04). It begins with the step that the server misses.
class RegistrationScreen extends ConsumerWidget {
  const RegistrationScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final texts = Texts.of(context);
    final registration = ref.watch(registrationProvider);
    ref.listen(languageProvider, (_, _) {
      // The words of a failure have the language of their request.
      if (ref.read(registrationProvider).hasError) {
        ref.invalidate(registrationProvider);
      }
    });
    return switch (registration.value) {
      // The home is on its way.
      Registration(isComplete: true) => const Scaffold(),
      Registration(hasName: true, missingDocument: final type?) =>
        DocumentScreen(type, key: ValueKey(type)),
      _ => ScreenFrame(
        title: texts.registration,
        children: [
          LoadedPart(
            value: registration,
            onTryAgain: () => ref.invalidate(registrationProvider),
            builder: (context, _) => Column(
              crossAxisAlignment: CrossAxisAlignment.stretch,
              spacing: Gaps.medium,
              children: [
                Text(texts.nameText),
                NameForm(
                  label: texts.goOn,
                  onName: ref.read(registrationProvider.notifier).giveName,
                ),
              ],
            ),
          ),
          const WayOut(),
        ],
      ),
    };
  }
}

/// Nobody has to finish a registration: the sign-out, and the deletion of the account.
class WayOut extends ConsumerWidget {
  const WayOut({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) => Column(
    crossAxisAlignment: CrossAxisAlignment.stretch,
    spacing: Gaps.small,
    children: [
      TextButton(
        onPressed: () => ref.read(coreProvider).account.signOut().ignore(),
        child: Text(Texts.of(context).otherNumber),
      ),
      const DeletionButton(),
    ],
  );
}
