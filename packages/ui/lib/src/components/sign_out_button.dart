import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:material_ui/material_ui.dart';
import 'package:taxi_ui/src/components/turning_icon.dart';
import 'package:taxi_ui/src/l10n/generated/texts.dart';
import 'package:taxi_ui/src/state/providers.dart';

/// Ends the session on this phone.
class SignOutButton extends ConsumerWidget {
  const SignOutButton({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) => OutlinedButton.icon(
    icon: const TurningIcon(Icons.logout),
    label: Text(Texts.of(context).signOut),
    onPressed: () => ref.read(coreProvider).account.signOut().ignore(),
  );
}
