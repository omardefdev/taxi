import 'dart:math';
import 'dart:typed_data';
import 'dart:ui' as ui;

import 'package:material_ui/material_ui.dart';
import 'package:taxi_maps/src/library/map_library.dart';
import 'package:taxi_maps/src/map_marker.dart';

/// The picture of a kind of marker, drawn from the colours of the theme. Its middle is the place. The
/// kinds differ in their form too, and not in their colour alone. A vehicle looks to the north.
final class MarkerPicture implements MapPicture {
  const MarkerPicture(this.kind, this.colors, {required this.pixels});

  /// The width and the height, in points.
  static const double size = 32;

  final MarkerKind kind;
  final ColorScheme colors;

  @override
  final double pixels;

  @override
  Future<Uint8List> png() async {
    final recorder = ui.PictureRecorder();
    paint(Canvas(recorder)..scale(pixels));
    final picture = recorder.endRecording();
    final side = (size * pixels).ceil();
    final image = await picture.toImage(side, side);
    picture.dispose();
    final bytes = await image.toByteData(format: ui.ImageByteFormat.png);
    image.dispose();
    return bytes!.buffer.asUint8List();
  }

  /// Draws it into a square with the side [size].
  void paint(Canvas canvas) {
    const middle = Offset(size / 2, size / 2);
    final edge = Paint()..color = colors.surface;
    void circle(double radius, Color color) =>
        canvas.drawCircle(middle, radius, Paint()..color = color);
    void square(double side, Paint paint) => canvas.drawRRect(
      RRect.fromRectAndRadius(
        Rect.fromCenter(center: middle, width: side, height: side),
        const Radius.circular(3),
      ),
      paint,
    );
    switch (kind) {
      case MarkerKind.start:
        circle(11, colors.surface);
        circle(9, colors.primary);
        circle(4, colors.surface);
      case MarkerKind.end:
        square(22, edge);
        square(18, Paint()..color = colors.error);
        square(7, edge);
      case MarkerKind.place:
        circle(9, colors.surface);
        circle(7, colors.tertiary);
      case MarkerKind.own:
        circle(15, colors.primary.withValues(alpha: 0.25));
        circle(8, colors.surface);
        circle(6, colors.primary);
      case MarkerKind.vehicle:
        circle(15, colors.surface);
        circle(13, colors.inverseSurface);
        final arrow = Path()
          ..moveTo(middle.dx, 6)
          ..lineTo(middle.dx + 7, 23)
          ..lineTo(middle.dx, 19)
          ..lineTo(middle.dx - 7, 23)
          ..close();
        canvas.drawPath(arrow, edge);
    }
  }
}

/// The pin in the middle of a map. Its tip is the place.
class MapPin extends StatelessWidget {
  const MapPin({super.key});

  static const size = Size(32, 44);

  @override
  Widget build(BuildContext context) =>
      CustomPaint(size: size, painter: _Pin(Theme.of(context).colorScheme));
}

class _Pin extends CustomPainter {
  const _Pin(this.colors);

  final ColorScheme colors;

  @override
  void paint(Canvas canvas, Size size) {
    final tip = Offset(size.width / 2, size.height);
    _drop(canvas, tip, size.width / 2, Paint()..color = colors.surface);
    _drop(canvas, tip, size.width / 2 - 2, Paint()..color = colors.primary);
    canvas.drawCircle(
      Offset(tip.dx, size.width / 2),
      size.width / 6,
      Paint()..color = colors.surface,
    );
  }

  /// A circle with the radius [radius], whose two tangents meet in the tip. The middle of the circle
  /// is as far from the top as from both sides.
  void _drop(Canvas canvas, Offset tip, double radius, Paint paint) {
    final middle = Offset(tip.dx, tip.dx);
    final angle = acos(radius / (tip.dy - middle.dy));
    canvas.drawPath(
      Path()
        ..moveTo(tip.dx, tip.dy)
        ..arcTo(
          Rect.fromCircle(center: middle, radius: radius),
          pi / 2 + angle,
          2 * pi - 2 * angle,
          false,
        )
        ..close(),
      paint,
    );
  }

  @override
  bool shouldRepaint(_Pin before) => before.colors != colors;
}
