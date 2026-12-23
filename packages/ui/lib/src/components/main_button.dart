import 'package:material_ui/material_ui.dart';
import 'package:taxi_ui/src/l10n/generated/texts.dart';
import 'package:taxi_ui/src/theme/taxi_theme.dart';

/// The one button that leads on. While its work runs it shows that, and it cannot be pressed again.
class MainButton extends StatelessWidget {
  const MainButton({
    required this.label,
    required this.onPressed,
    this.isBusy = false,
    super.key,
  });

  final String label;

  /// Null while there is nothing to send yet.
  final VoidCallback? onPressed;
  final bool isBusy;

  @override
  Widget build(BuildContext context) => FilledButton(
    onPressed: isBusy ? null : onPressed,
    child: isBusy
        ? SizedBox.square(
            dimension: Sizes.icon,
            child: CircularProgressIndicator(
              semanticsLabel: Texts.of(context).loading,
            ),
          )
        : Text(label, textAlign: TextAlign.center),
  );
}
