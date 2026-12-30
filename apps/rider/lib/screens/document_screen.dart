import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:material_ui/material_ui.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_rider/screens/registration_screen.dart';
import 'package:taxi_rider/state/registration_flow.dart';
import 'package:taxi_ui/taxi_ui.dart';

/// The version of a document that is in force, in one language. Another language is another text.
final _documentProvider = FutureProvider.autoDispose
    .family<DocumentInForce, (DocumentType, AppLanguage)>(
      (ref, wanted) => ref.watch(coreProvider).account.readDocument(wanted.$1),
    );

/// Shows a document and asks the rider to accept it (S-R-04). The button stands below the last line
/// and does nothing before the text is there (C-06 BR-7). The state "new version" of an account that
/// is active is PLAN-39.
class DocumentScreen extends ConsumerStatefulWidget {
  const DocumentScreen(this.type, {super.key});

  final DocumentType type;

  @override
  ConsumerState<DocumentScreen> createState() => _DocumentScreenState();
}

class _DocumentScreenState extends ConsumerState<DocumentScreen> with Sending {
  /// Whether another version came into force while the rider read.
  bool _hasChanged = false;

  Future<void> _accept(DocumentInForce shown) => send(() async {
    try {
      await ref.read(registrationProvider.notifier).accept(shown);
    } on Refusal catch (refusal) {
      if (refusal.code != ErrorCodes.versionConflict || !mounted) {
        rethrow;
      }
      setState(() => _hasChanged = true);
      ref.invalidate(_documentProvider);
    }
  });

  @override
  Widget build(BuildContext context) {
    forgetFailureWithLanguage();
    final texts = Texts.of(context);
    final language = ref.watch(languageProvider);
    final read = ref.watch(_documentProvider((widget.type, language)));
    // While it is read again, nobody knows whether the text of before is still in force.
    final document = read.isLoading
        ? const AsyncLoading<DocumentInForce>()
        : read;
    final shown = document.value;
    void readAgain() => ref.invalidate(_documentProvider);
    return ScreenFrame(
      // Another text begins at its first line.
      key: ValueKey((language, shown?.number)),
      title: switch (widget.type) {
        DocumentType.privacyPolicy => texts.privacyPolicy,
        DocumentType.terms || DocumentType.unknown => texts.terms,
      },
      children: [
        if (_hasChanged)
          Notice(title: texts.documentChanged, text: texts.documentChangedText),
        if (document.error case Refusal(code: ErrorCodes.notFound))
          Notice(
            title: texts.documentMissing,
            text: texts.documentMissingText,
            icon: Icons.error_outline,
            isProblem: true,
            children: [
              OutlinedButton(onPressed: readAgain, child: Text(texts.tryAgain)),
              const HelpButton(),
            ],
          )
        else
          LoadedPart(
            value: document,
            onTryAgain: readAgain,
            builder: (context, document) => _TextOfDocument(document),
          ),
        if (failure case final failure?) FailureNotice(failure),
        MainButton(
          label: texts.accept,
          isBusy: isSending,
          onPressed: shown == null ? null : () => _accept(shown),
        ),
        const WayOut(),
      ],
    );
  }
}

class _TextOfDocument extends StatelessWidget {
  const _TextOfDocument(this.document);

  final DocumentInForce document;

  @override
  Widget build(BuildContext context) {
    final texts = Texts.of(context);
    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      spacing: Gaps.medium,
      children: [
        if (document.isSample) Notice(title: texts.sampleText),
        Text(texts.versionInForce(document.number)),
        // One text for each paragraph, because a long document in one is slow.
        for (final paragraph in document.text.split('\n'))
          if (paragraph.trim().isNotEmpty) Text(paragraph),
      ],
    );
  }
}
