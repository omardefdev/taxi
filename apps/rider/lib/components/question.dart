import 'package:material_ui/material_ui.dart';

/// Asks something that has two answers, before anything happens. No answer is a no.
Future<bool> ask(
  BuildContext context, {
  required String title,
  required String text,
  required String yes,
  required String no,
}) async =>
    await showDialog<bool>(
      context: context,
      builder: (context) => AlertDialog(
        title: Text(title),
        content: Text(text),
        scrollable: true,
        actions: [
          TextButton(
            onPressed: () => Navigator.of(context).pop(false),
            child: Text(no),
          ),
          FilledButton(
            onPressed: () => Navigator.of(context).pop(true),
            child: Text(yes),
          ),
        ],
      ),
    ) ??
    false;
