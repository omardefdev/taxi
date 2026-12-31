import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:material_ui/material_ui.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_maps/taxi_maps.dart';
import 'package:taxi_own_location/taxi_own_location.dart';
import 'package:taxi_rider/components/map_with_sheet.dart';
import 'package:taxi_rider/components/point_row.dart';
import 'package:taxi_rider/state/chosen_place.dart';
import 'package:taxi_rider/state/own_location.dart';
import 'package:taxi_rider/state/place_names.dart';
import 'package:taxi_ui/taxi_ui.dart';

/// Lets a person set a point by hand, and answers with it, or with null. [from] is the point of before.
Future<ChosenPlace?> choosePointOnMap(
  BuildContext context, {
  required String label,
  GeoPoint? from,
}) => Navigator.of(context).push(
  MaterialPageRoute(
    builder: (_) => PinScreen(label: label, from: from),
  ),
);

/// The pin, «الدبوس» (S-R-06, PLAN-23 section 3.12). It needs no answer of the server.
class PinScreen extends ConsumerStatefulWidget {
  const PinScreen({required this.label, this.from, super.key});

  /// What the point is for.
  final String label;
  final GeoPoint? from;

  @override
  ConsumerState<PinScreen> createState() => _PinScreenState();
}

class _PinScreenState extends ConsumerState<PinScreen> {
  static const _near = 16.0;

  final _map = TaxiMapController();
  late final PinNaming _naming;
  late final MapView? _opening = switch ((
    widget.from,
    ref.read(ownLocationStateProvider),
  )) {
    (final from?, _) => MapView.place(from, zoom: _near),
    (null, OwnLocationFound(:final place)) => MapView.place(place, zoom: _near),
    _ => null,
  };

  PlaceOnMap? _pin;

  @override
  void initState() {
    super.initState();
    _naming = PinNaming(
      ref.read(placeNamesProvider),
      onNamed: (named) => setState(() => _pin = named),
    );
  }

  @override
  void dispose() {
    _naming.stop();
    _map.dispose();
    super.dispose();
  }

  void _onRest(GeoPoint place) {
    setState(() => _pin = PlaceOnMap(place, isUnderPin: true));
    _naming.rest(place);
  }

  @override
  Widget build(BuildContext context) {
    final texts = Texts.of(context);
    ref.listen(languageProvider, (_, _) => _naming.askAgain());
    return Scaffold(
      body: MapWithSheet(
        controller: _map,
        opening: _opening,
        onRest: _onRest,
        onOwnLocation: (found) =>
            _map.show(MapView.place(found.place, zoom: _near)),
        buttons: [
          MapButton(
            icon: Icons.arrow_back,
            label: MaterialLocalizations.of(context).backButtonTooltip,
            onPressed: () => Navigator.of(context).pop(),
          ),
        ],
        sheet: [
          PointRow(
            label: widget.label,
            icon: Icons.push_pin_outlined,
            place: _pin,
            whenEmpty: texts.pointOnMap,
          ),
          MainButton(
            label: texts.takePoint,
            onPressed: _pin == null
                ? null
                : () => Navigator.of(context).pop(_pin),
          ),
        ],
      ),
    );
  }
}
