import 'package:flutter/rendering.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:material_ui/material_ui.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_maps/taxi_maps.dart';
import 'package:taxi_own_location/taxi_own_location.dart';
import 'package:taxi_rider/state/own_location.dart';
import 'package:taxi_ui/taxi_ui.dart';

/// A map that fills its place, with the own location on it, buttons at its top and a sheet at its bottom. The
/// middle of the map, and with it the pin, is the middle of the part that stays free.
class MapWithSheet extends ConsumerStatefulWidget {
  const MapWithSheet({
    required this.controller,
    required this.sheet,
    required this.onOwnLocation,
    this.opening,
    this.buttons = const [],
    this.markers = const [],
    this.line = const [],
    this.footer = const [],
    this.topic,
    this.isTyping = false,
    this.hasPin = true,
    this.onRest,
    this.onCovered,
    super.key,
  });

  final TaxiMapController controller;
  final MapView? opening;

  /// One below the other. A sheet that is higher than its share of the screen scrolls.
  final List<Widget> sheet;

  /// Below the sheet, where it stays in sight while the rest scrolls.
  final List<Widget> footer;

  /// What the sheet is about. With another one it begins again at its top, so that a new notice is seen.
  final Object? topic;

  /// Whether the keyboard covers a part of the screen. The sheet may take all that is left then, so that a person
  /// sees what is typed.
  final bool isTyping;

  /// At the top, before the button of the own location.
  final List<Widget> buttons;

  /// The person wants to see the own location.
  final ValueChanged<OwnLocationFound> onOwnLocation;

  final List<MapMarker> markers;

  /// The places of a route, from its beginning to its end.
  final List<GeoPoint> line;
  final bool hasPin;
  final ValueChanged<GeoPoint>? onRest;

  /// The sheet became higher or lower, so another part of the map is free.
  final VoidCallback? onCovered;

  @override
  ConsumerState<MapWithSheet> createState() => _MapWithSheetState();
}

class _MapWithSheetState extends ConsumerState<MapWithSheet> {
  /// The map keeps at least the rest of the screen.
  static const _shareOfSheet = 0.6;

  double _sheetHeight = 0;

  /// The map knows the new part after the next frame. A view that comes before it would be one for the old part.
  void _tellCovered() => WidgetsBinding.instance.addPostFrameCallback((_) {
    if (mounted) {
      widget.onCovered?.call();
    }
  });

  @override
  Widget build(BuildContext context) {
    final location = ref.watch(ownLocationStateProvider);
    final edges = MediaQuery.paddingOf(context);
    return LayoutBuilder(
      builder: (context, limits) => Stack(
        fit: StackFit.expand,
        children: [
          TaxiMap(
            controller: widget.controller,
            opening: widget.opening,
            hasPin: widget.hasPin,
            onRest: widget.onRest,
            covered: EdgeInsetsDirectional.only(
              top: edges.top + Sizes.touch + 2 * Gaps.small,
              bottom: _sheetHeight,
            ),
            line: widget.line,
            markers: [
              if (location is OwnLocationFound)
                MapMarker(
                  id: MarkerKind.own.name,
                  place: location.place,
                  kind: MarkerKind.own,
                ),
              ...widget.markers,
            ],
          ),
          Align(
            alignment: AlignmentDirectional.topCenter,
            child: SafeArea(
              child: Padding(
                padding: const EdgeInsetsDirectional.all(Gaps.small),
                child: Row(
                  spacing: Gaps.small,
                  children: [
                    ...widget.buttons,
                    const Spacer(),
                    _LocationButton(location, onPressed: widget.onOwnLocation),
                  ],
                ),
              ),
            ),
          ),
          Align(
            alignment: AlignmentDirectional.bottomCenter,
            child: _Measured(
              onHeight: (height) {
                if (mounted) {
                  setState(() => _sheetHeight = height);
                  _tellCovered();
                }
              },
              child: _Sheet(
                height:
                    limits.maxHeight * (widget.isTyping ? 1 : _shareOfSheet),
                topic: widget.topic,
                footer: widget.footer,
                children: widget.sheet,
              ),
            ),
          ),
        ],
      ),
    );
  }
}

/// A round button on the map. Its words are for a screen reader and for a long touch.
class MapButton extends StatelessWidget {
  const MapButton({
    required this.icon,
    required this.label,
    required this.onPressed,
    super.key,
  });

  final IconData icon;
  final String label;
  final VoidCallback? onPressed;

  @override
  Widget build(BuildContext context) => IconButton.filledTonal(
    icon: Icon(icon),
    tooltip: label,
    constraints: const BoxConstraints.tightFor(
      width: Sizes.touch,
      height: Sizes.touch,
    ),
    onPressed: onPressed,
  );
}

class _LocationButton extends StatelessWidget {
  const _LocationButton(this.location, {required this.onPressed});

  final OwnLocationState location;
  final ValueChanged<OwnLocationFound> onPressed;

  @override
  Widget build(BuildContext context) {
    final texts = Texts.of(context);
    return switch (location) {
      final OwnLocationFound found => MapButton(
        icon: Icons.my_location,
        label: texts.backToOwnLocation,
        onPressed: () => onPressed(found),
      ),
      OwnLocationAwaited() => MapButton(
        icon: Icons.location_searching,
        label: texts.ownLocationAwaited,
        onPressed: null,
      ),
      _ => const SizedBox.shrink(),
    };
  }
}

class _Sheet extends StatelessWidget {
  const _Sheet({
    required this.height,
    required this.topic,
    required this.footer,
    required this.children,
  });

  final double height;
  final Object? topic;
  final List<Widget> footer;
  final List<Widget> children;

  @override
  Widget build(BuildContext context) => Material(
    color: Theme.of(context).colorScheme.surface,
    elevation: Gaps.tiny,
    borderRadius: const BorderRadius.vertical(
      top: Radius.circular(Sizes.corner),
    ),
    child: SafeArea(
      top: false,
      child: ConstrainedBox(
        constraints: BoxConstraints(maxHeight: height),
        child: Column(
          mainAxisSize: MainAxisSize.min,
          children: [
            Flexible(
              child: SingleChildScrollView(
                key: ValueKey(topic),
                child: _Part(children),
              ),
            ),
            if (footer.isNotEmpty) ...[const Divider(height: 1), _Part(footer)],
          ],
        ),
      ),
    ),
  );
}

/// Widgets one below the other, no wider than a form.
class _Part extends StatelessWidget {
  const _Part(this.children);

  final List<Widget> children;

  @override
  Widget build(BuildContext context) => Padding(
    padding: const EdgeInsetsDirectional.all(Gaps.medium),
    child: Center(
      heightFactor: 1,
      child: ConstrainedBox(
        constraints: const BoxConstraints(maxWidth: Sizes.form),
        child: Column(
          mainAxisSize: MainAxisSize.min,
          crossAxisAlignment: CrossAxisAlignment.stretch,
          spacing: Gaps.small,
          children: children,
        ),
      ),
    ),
  );
}

/// Tells how high its child became, after the frame that built it.
class _Measured extends SingleChildRenderObjectWidget {
  const _Measured({required this.onHeight, required super.child});

  final ValueChanged<double> onHeight;

  @override
  RenderObject createRenderObject(BuildContext context) =>
      _RenderMeasured(onHeight);

  @override
  void updateRenderObject(BuildContext context, _RenderMeasured render) =>
      render.onHeight = onHeight;
}

class _RenderMeasured extends RenderProxyBox {
  _RenderMeasured(this.onHeight);

  ValueChanged<double> onHeight;
  double? _told;

  @override
  void performLayout() {
    super.performLayout();
    final height = size.height;
    if (height != _told) {
      _told = height;
      WidgetsBinding.instance.addPostFrameCallback((_) => onHeight(height));
    }
  }
}
