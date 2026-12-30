import 'package:go_router/go_router.dart';
import 'package:material_ui/material_ui.dart';
import 'package:taxi_ui/src/l10n/generated/texts.dart';
import 'package:taxi_ui/src/start/navigation.dart';

/// The way to the deletion of the account. Only a screen of an app that has one shows it.
class DeletionButton extends StatelessWidget {
  const DeletionButton({super.key});

  @override
  Widget build(BuildContext context) => TextButton(
    onPressed: () => context.push(Places.deletion).ignore(),
    child: Text(Texts.of(context).deleteAccount),
  );
}
