import 'package:material_ui/material_ui.dart';
import 'package:taxi_ui/src/components/digits_formatter.dart';
import 'package:taxi_ui/src/l10n/generated/texts.dart';
import 'package:taxi_ui/src/theme/taxi_theme.dart';

/// The field of a verification code: one cell for each digit, from left to right in both languages.
///
/// A cell shows that it is full, and never what was typed. The text field itself lies above the cells
/// and is not painted, because Flutter shows the last typed character of a hidden text for a moment.
/// Neither the phone nor its keyboard completes the code, suggests one or learns it, and nothing can
/// be copied out of it (R-11, C-11 BR-10).
class CodeField extends StatefulWidget {
  const CodeField({
    required this.controller,
    required this.length,
    required this.onDone,
    this.isEnabled = true,
    super.key,
  });

  final TextEditingController controller;
  final int length;
  final VoidCallback onDone;
  final bool isEnabled;

  @override
  State<CodeField> createState() => _CodeFieldState();
}

class _CodeFieldState extends State<CodeField> {
  final _focus = FocusNode();

  @override
  void dispose() {
    _focus.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) => Stack(
    children: [
      ExcludeSemantics(
        child: ListenableBuilder(
          listenable: Listenable.merge([widget.controller, _focus]),
          builder: (context, _) => Row(
            textDirection: TextDirection.ltr,
            spacing: Gaps.small,
            children: [
              for (var place = 0; place < widget.length; place++)
                Expanded(child: _cell(context, place)),
            ],
          ),
        ),
      ),
      Positioned.fill(
        child: ListenableBuilder(
          listenable: widget.controller,
          builder: (context, field) => Semantics(
            // A screen reader says how far the typing is, because the digits are hidden from it too.
            value: Texts.of(context)
                .digitsTyped(widget.controller.text.length, widget.length),
            child: field,
          ),
          child: Opacity(
            opacity: 0,
            alwaysIncludeSemantics: true,
            child: TextField(
              controller: widget.controller,
              focusNode: _focus,
              enabled: widget.isEnabled,
              autofocus: true,
              obscureText: true,
              showCursor: false,
              enableInteractiveSelection: false,
              expands: false,
              textDirection: TextDirection.ltr,
              keyboardType: TextInputType.number,
              textInputAction: TextInputAction.done,
              inputFormatters: [DigitsFormatter(most: widget.length)],
              autofillHints: null,
              autocorrect: false,
              enableSuggestions: false,
              enableIMEPersonalizedLearning: false,
              onSubmitted: (_) => widget.onDone(),
              decoration: InputDecoration(
                labelText: Texts.of(context).verificationCode,
              ),
            ),
          ),
        ),
      ),
    ],
  );

  Widget _cell(BuildContext context, int place) {
    final colors = Theme.of(context).colorScheme;
    final typed = widget.controller.text.length;
    final isNext =
        _focus.hasFocus &&
        (place == typed || typed == widget.length && place == typed - 1);
    return Container(
      height: Sizes.touch,
      alignment: Alignment.center,
      decoration: BoxDecoration(
        color: widget.isEnabled ? colors.surface : colors.surfaceContainerHigh,
        borderRadius: BorderRadius.circular(Sizes.corner),
        border: Border.all(
          color: isNext ? colors.primary : colors.outline,
          width: isNext ? 2 : 1,
        ),
      ),
      child: place < typed
          ? Icon(Icons.circle, size: Gaps.medium, color: colors.onSurface)
          : null,
    );
  }
}
