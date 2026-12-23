import 'dart:async';

import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_ui/src/state/providers.dart';

/// A form that sends one thing at a time, and keeps why the last try failed.
mixin Sending<W extends ConsumerStatefulWidget> on ConsumerState<W> {
  bool isSending = false;
  ApiFailure? failure;

  Future<void> send(Future<void> Function() action) async {
    if (isSending) {
      return;
    }
    setState(() {
      isSending = true;
      failure = null;
    });
    try {
      await action();
    } on ApiFailure catch (reason) {
      if (mounted) {
        setState(() => failure = reason);
      }
    } finally {
      if (mounted) {
        setState(() => isSending = false);
      }
    }
  }

  /// The words of the server have the language of their request, so they go when it changes. A
  /// `build` calls it.
  void forgetFailureWithLanguage() => ref.listen(languageProvider, (_, _) {
    if (failure != null) {
      setState(() => failure = null);
    }
  });
}
