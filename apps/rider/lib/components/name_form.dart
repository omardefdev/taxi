import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:material_ui/material_ui.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_ui/taxi_ui.dart';

/// Asks for the name of the rider. The server decides what a name is (F-01 BR-10), and its words
/// stand below the field.
class NameForm extends ConsumerStatefulWidget {
  const NameForm({
    required this.label,
    required this.onName,
    this.name = '',
    super.key,
  });

  /// The name of before. The button waits for another one.
  final String name;

  /// What the button does with the name.
  final String label;
  final Future<void> Function(String name) onName;

  @override
  ConsumerState<NameForm> createState() => _NameFormState();
}

class _NameFormState extends ConsumerState<NameForm> with Sending {
  late final _typed = TextEditingController(text: widget.name);
  bool _isMissing = false;

  @override
  void dispose() {
    _typed.dispose();
    super.dispose();
  }

  bool get _isNew => widget.name.isEmpty || _typed.text.trim() != widget.name;

  Future<void> _send() async {
    final name = _typed.text.trim();
    if (name.isEmpty) {
      setState(() => _isMissing = true);
      return;
    }
    if (_isNew) {
      await send(() => widget.onName(name));
    }
  }

  @override
  Widget build(BuildContext context) {
    forgetFailureWithLanguage();
    final texts = Texts.of(context);
    final refusedName = switch (failure) {
      Refusal(:final problem) => problem.errors?['name']?.firstOrNull?.message,
      _ => null,
    };
    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      spacing: Gaps.medium,
      children: [
        TextField(
          controller: _typed,
          enabled: !isSending,
          textCapitalization: TextCapitalization.words,
          textInputAction: TextInputAction.done,
          onChanged: (_) => setState(() {
            _isMissing = false;
            failure = null;
          }),
          onSubmitted: (_) => _send(),
          decoration: InputDecoration(
            labelText: texts.name,
            errorText: _isMissing ? texts.nameMissing : refusedName,
          ),
        ),
        if (failure case final failure? when refusedName == null)
          FailureNotice(failure),
        MainButton(
          label: widget.label,
          isBusy: isSending,
          onPressed: _isNew ? _send : null,
        ),
      ],
    );
  }
}
