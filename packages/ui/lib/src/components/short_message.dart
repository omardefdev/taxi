import 'package:material_ui/material_ui.dart';

/// Shows a sentence at the bottom of the screen for a few seconds.
void showShortMessage(BuildContext context, String text) {
  ScaffoldMessenger.of(context)
    ..hideCurrentSnackBar()
    ..showSnackBar(SnackBar(content: Text(text)));
}
