import 'package:material_ui/material_ui.dart';
import 'package:taxi_ui/src/theme/taxi_theme.dart';

/// A framed message inside a screen. A screen reader says it as soon as it appears.
class Notice extends StatelessWidget {
  const Notice({
    required this.title,
    this.text,
    this.icon = Icons.info_outline,
    this.isProblem = false,
    this.children = const [],
    super.key,
  });

  final String title;
  final String? text;
  final IconData icon;
  final bool isProblem;

  /// What stands below the text, for example a button.
  final List<Widget> children;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final colors = theme.colorScheme;
    final (back, front) = isProblem
        ? (colors.errorContainer, colors.onErrorContainer)
        : (colors.surfaceContainerHigh, colors.onSurface);
    return Material(
      color: back,
      borderRadius: BorderRadius.circular(Sizes.corner),
      child: Padding(
        padding: const EdgeInsetsDirectional.all(Gaps.medium),
        child: Row(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Icon(icon, color: front),
            const SizedBox(width: Gaps.medium),
            Expanded(
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.stretch,
                children: [
                  Semantics(
                    container: true,
                    liveRegion: true,
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.stretch,
                      children: [
                        Text(
                          title,
                          style: theme.textTheme.titleMedium?.copyWith(
                            color: front,
                          ),
                        ),
                        if (text case final text?)
                          Text(
                            text,
                            style: theme.textTheme.bodyMedium?.copyWith(
                              color: front,
                            ),
                          ),
                      ],
                    ),
                  ),
                  for (final child in children)
                    Padding(
                      padding: const EdgeInsetsDirectional.only(
                        top: Gaps.small,
                      ),
                      child: DefaultTextStyle.merge(
                        style: theme.textTheme.bodyMedium?.copyWith(
                          color: front,
                        ),
                        child: child,
                      ),
                    ),
                ],
              ),
            ),
          ],
        ),
      ),
    );
  }
}
