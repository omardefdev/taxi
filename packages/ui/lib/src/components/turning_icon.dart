import 'package:flutter/widgets.dart';

/// An icon that points somewhere, for example out of a door. In Arabic it points to the other side.
/// Few icons of Material turn by themselves.
class TurningIcon extends StatelessWidget {
  const TurningIcon(this.icon, {super.key});

  final IconData icon;

  @override
  Widget build(BuildContext context) => Transform.flip(
    flipX: Directionality.of(context) == TextDirection.rtl,
    child: Icon(icon),
  );
}
