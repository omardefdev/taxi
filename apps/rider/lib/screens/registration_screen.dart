import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:material_ui/material_ui.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_ui/taxi_ui.dart';

/// Asks a new rider for the name (S-R-03). PLAN-22 and PLAN-39 add the terms.
class RegistrationScreen extends ConsumerStatefulWidget {
  const RegistrationScreen({super.key});

  @override
  ConsumerState<RegistrationScreen> createState() => _RegistrationScreenState();
}

class _RegistrationScreenState extends ConsumerState<RegistrationScreen>
    with Sending {
  final _name = TextEditingController();
  bool _isMissing = false;

  @override
  void initState() {
    super.initState();
    _check().ignore();
  }

  /// The account may be finished on another phone already, or blocked. The session follows the
  /// answer. Without one the registration simply goes on.
  Future<void> _check() async {
    try {
      await ref.read(coreProvider).account.readProfile();
    } on ApiFailure {
      return;
    }
  }

  @override
  void dispose() {
    _name.dispose();
    super.dispose();
  }

  Future<void> _register() async {
    final name = _name.text.trim();
    if (name.isEmpty) {
      setState(() => _isMissing = true);
      return;
    }
    await send(() => ref.read(coreProvider).account.register(name));
  }

  @override
  Widget build(BuildContext context) {
    forgetFailureWithLanguage();
    final texts = Texts.of(context);
    final refusedName = switch (failure) {
      Refusal(:final problem) => problem.errors?['name']?.firstOrNull?.message,
      _ => null,
    };
    return ScreenFrame(
      title: texts.registration,
      children: [
        Text(texts.nameText),
        TextField(
          controller: _name,
          enabled: !isSending,
          textCapitalization: TextCapitalization.words,
          textInputAction: TextInputAction.done,
          onChanged: (_) => setState(() {
            _isMissing = false;
            failure = null;
          }),
          onSubmitted: (_) => _register(),
          decoration: InputDecoration(
            labelText: texts.name,
            errorText: _isMissing ? texts.nameMissing : refusedName,
          ),
        ),
        if (failure case final failure? when refusedName == null)
          FailureNotice(failure),
        MainButton(label: texts.goOn, isBusy: isSending, onPressed: _register),
        TextButton(
          onPressed: isSending
              ? null
              : () => ref.read(coreProvider).account.signOut().ignore(),
          child: Text(texts.otherNumber),
        ),
      ],
    );
  }
}
