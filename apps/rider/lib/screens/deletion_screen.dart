import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:material_ui/material_ui.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_rider/state/deletion_flow.dart';
import 'package:taxi_ui/taxi_ui.dart';

/// Deletes the account: first what goes and what stays, then the code of the SMS and the last button
/// (S-R-16). A blocked rider has no session, so the first step asks for the number.
class DeletionScreen extends ConsumerStatefulWidget {
  const DeletionScreen({super.key});

  @override
  ConsumerState<DeletionScreen> createState() => _DeletionScreenState();
}

class _DeletionScreenState extends ConsumerState<DeletionScreen> with Sending {
  Future<void> _sendCode() =>
      send(() => ref.read(deletionProvider.notifier).sendCode());

  Future<void> _delete(String code) async {
    try {
      await ref.read(deletionProvider.notifier).verify(code);
    } on Refusal catch (refusal) {
      if (refusal.code != ErrorCodes.openTripExists || !mounted) {
        rethrow;
      }
      // The code is used up, and the first step says why.
      setState(() => failure = refusal);
    }
  }

  @override
  Widget build(BuildContext context) {
    forgetFailureWithLanguage();
    final texts = Texts.of(context);
    final session = ref.watch(sessionProvider);
    if (session is SignedOut) {
      // The account is deleted, and the sign-in is on its way.
      return const Scaffold();
    }
    final sent = ref.watch(deletionProvider);
    final keep = TextButton(
      onPressed: () =>
          context.canPop() ? context.pop() : context.go(Places.home),
      child: Text(texts.keepAccount),
    );
    if (sent != null) {
      return ScreenFrame(
        key: const ValueKey('code'),
        title: texts.deleteAccount,
        children: [
          Text(texts.deletionIsFinal),
          CodeEntry(
            sent: sent,
            label: texts.deleteForGood,
            onCode: _delete,
            onNewCode: () =>
                ref.read(deletionProvider.notifier).sendCode(sent.phone),
          ),
          keep,
        ],
      );
    }
    final notice = switch (failure) {
      final failure? => FailureNotice(failure),
      null => null,
    };
    final isTripOpen = switch (failure) {
      Refusal(:final code) => code == ErrorCodes.openTripExists,
      _ => false,
    };
    return ScreenFrame(
      key: const ValueKey('explanation'),
      title: texts.deleteAccount,
      children: [
        // It ended the step after this one. Every other failure stands at the button.
        if (isTripOpen) ?notice,
        Text(texts.deletionGoes),
        Text(texts.deletionStays),
        Text(texts.deletionNewAccount),
        Notice(title: texts.deletionIsFinal, icon: Icons.warning_amber),
        if (session is AccountBlocked) ...[
          Text(texts.deletionNumberText),
          PhoneForm(onPhone: ref.read(deletionProvider.notifier).sendCode),
        ] else ...[
          Text(texts.deletionCodeText),
          if (!isTripOpen) ?notice,
          MainButton(
            label: texts.sendCode,
            isBusy: isSending,
            onPressed: _sendCode,
          ),
        ],
        keep,
      ],
    );
  }
}
