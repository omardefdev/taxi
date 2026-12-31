import 'package:material_ui/material_ui.dart';
import 'package:taxi_ui/taxi_ui.dart';

/// A field in which a person types what he looks for.
class SearchField extends StatelessWidget {
  const SearchField({
    required this.controller,
    required this.label,
    required this.onChanged,
    this.focus,
    this.hasFocusAtStart = false,
    super.key,
  });

  final TextEditingController controller;
  final String label;
  final ValueChanged<String> onChanged;
  final FocusNode? focus;
  final bool hasFocusAtStart;

  @override
  Widget build(BuildContext context) => TextField(
    controller: controller,
    focusNode: focus,
    autofocus: hasFocusAtStart,
    textInputAction: TextInputAction.search,
    // A place is no word of a dictionary, and the keyboard learns none of it.
    autocorrect: false,
    enableSuggestions: false,
    enableIMEPersonalizedLearning: false,
    onChanged: onChanged,
    decoration: InputDecoration(
      labelText: label,
      suffixIcon: ListenableBuilder(
        listenable: controller,
        builder: (context, _) => controller.text.isEmpty
            ? const Icon(Icons.search)
            : IconButton(
                icon: const Icon(Icons.close),
                tooltip: Texts.of(context).clear,
                onPressed: () {
                  controller.clear();
                  onChanged('');
                },
              ),
      ),
    ),
  );
}
