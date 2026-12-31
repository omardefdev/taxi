import 'package:material_ui/material_ui.dart';
import 'package:taxi_rider/state/chosen_place.dart';
import 'package:taxi_ui/taxi_ui.dart';

/// One of the trip points, or the point of an address: what it is for, and what the app knows of it.
class PointRow extends StatelessWidget {
  const PointRow({
    required this.label,
    required this.icon,
    required this.place,
    required this.whenEmpty,
    this.onChange,
    this.onClear,
    this.clearLabel,
    super.key,
  });

  final String label;
  final IconData icon;

  /// Null while there is none, and [whenEmpty] stands there.
  final ChosenPlace? place;
  final String whenEmpty;

  /// Leads to the choice of another one.
  final VoidCallback? onChange;
  final VoidCallback? onClear;
  final String? clearLabel;

  @override
  Widget build(BuildContext context) {
    final texts = Texts.of(context);
    final theme = Theme.of(context).textTheme;
    final detail = place?.detailIn(texts);
    return ListTile(
      contentPadding: EdgeInsetsDirectional.zero,
      minTileHeight: Sizes.touch,
      leading: Icon(icon),
      title: Text(label, style: theme.bodySmall),
      subtitle: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Text(
            DirectionOfText.own(place?.titleIn(texts) ?? whenEmpty),
            style: theme.titleMedium,
          ),
          if (detail != null)
            Text(DirectionOfText.own(detail), style: theme.bodySmall),
        ],
      ),
      trailing: onClear == null
          ? null
          : IconButton(
              icon: const Icon(Icons.close),
              tooltip: clearLabel,
              onPressed: onClear,
            ),
      onTap: onChange,
    );
  }
}
