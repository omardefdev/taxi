import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:material_ui/material_ui.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_own_location/taxi_own_location.dart';
import 'package:taxi_rider/components/place_choice.dart';
import 'package:taxi_rider/components/search_field.dart';
import 'package:taxi_rider/screens/pin_screen.dart';
import 'package:taxi_rider/state/chosen_place.dart';
import 'package:taxi_rider/state/own_location.dart';
import 'package:taxi_rider/state/place_search.dart';
import 'package:taxi_rider/state/trip_points.dart';
import 'package:taxi_ui/taxi_ui.dart';

/// Which of the two trip points a field is for.
enum TripField { pickup, destination }

/// The search with a field for each trip point (S-R-06). A choice fills the field that has the cursor.
class TripSearchScreen extends ConsumerStatefulWidget {
  const TripSearchScreen(this.first, {super.key});

  /// The field that has the cursor first.
  final TripField first;

  @override
  ConsumerState<TripSearchScreen> createState() => _TripSearchScreenState();
}

class _TripSearchScreenState extends ConsumerState<TripSearchScreen> {
  final _typed = {
    for (final field in TripField.values) field: TextEditingController(),
  };
  final _focus = {for (final field in TripField.values) field: FocusNode()};
  late TripField _active = widget.first;
  bool _isFilled = false;

  @override
  void initState() {
    super.initState();
    for (final field in TripField.values) {
      _focus[field]!.addListener(() {
        if (_focus[field]!.hasFocus && field != _active) {
          _activate(field);
        }
      });
    }
  }

  @override
  void didChangeDependencies() {
    super.didChangeDependencies();
    // The words of a place follow the language of the app.
    _fill();
    if (!_isFilled) {
      _isFilled = true;
      _selectAll(_active);
    }
  }

  @override
  void dispose() {
    for (final typed in _typed.values) {
      typed.dispose();
    }
    for (final focus in _focus.values) {
      focus.dispose();
    }
    super.dispose();
  }

  ChosenPlace? _placeOf(TripField field) {
    final TripPoints(:pickup, :destination) = ref.read(tripPointsProvider);
    return field == TripField.pickup ? pickup : destination;
  }

  /// Each field shows its point, and not the rest of a text that led to none.
  void _fill() {
    final texts = Texts.of(context);
    for (final MapEntry(key: field, value: typed) in _typed.entries) {
      typed.text = _placeOf(field)?.titleIn(texts) ?? '';
    }
  }

  void _selectAll(TripField field) {
    final typed = _typed[field]!;
    typed.selection = TextSelection(
      baseOffset: 0,
      extentOffset: typed.text.length,
    );
  }

  void _activate(TripField field) {
    _active = field;
    _fill();
    _selectAll(field);
    ref.read(placeSearchProvider.notifier).type('', _position);
  }

  GeoPoint? _position() => positionOfSearch(ref);

  void _choose(ChosenPlace place) {
    final keeper = ref.read(tripPointsProvider.notifier);
    switch (_active) {
      case TripField.pickup:
        keeper.setPickup(place);
      case TripField.destination:
        keeper.setDestination(place);
    }
    if (ref.read(tripPointsProvider).areBoth) {
      context.pop();
      return;
    }
    final other = _active == TripField.pickup
        ? TripField.destination
        : TripField.pickup;
    _activate(other);
    _focus[other]!.requestFocus();
  }

  Future<void> _pin() async {
    final field = _active;
    final place = await choosePointOnMap(
      context,
      label: _labelOf(field),
      from: _placeOf(field)?.point,
    );
    if (mounted && place != null) {
      _active = field;
      _choose(place);
    }
  }

  String _labelOf(TripField field) {
    final texts = Texts.of(context);
    return switch (field) {
      TripField.pickup => texts.pickupPoint,
      TripField.destination => texts.destination,
    };
  }

  @override
  Widget build(BuildContext context) {
    // The main map below holds them. This screen reads them, and stays right when it is alone.
    ref.watch(tripPointsProvider);
    return _SearchFrame(
      fields: [
        for (final field in TripField.values)
          SearchField(
            controller: _typed[field]!,
            focus: _focus[field],
            hasFocusAtStart: field == widget.first,
            label: _labelOf(field),
            onChanged: (text) =>
                ref.read(placeSearchProvider.notifier).type(text, _position),
          ),
      ],
      choice: PlaceChoice(onChosen: _choose, onPin: () => _pin().ignore()),
    );
  }
}

/// Lets a person look for the point of a saved address, and answers with it, or with null. [from] is the point of
/// before.
Future<ChosenPlace?> choosePoint(BuildContext context, {GeoPoint? from}) =>
    Navigator.of(context)
        .push(MaterialPageRoute(builder: (_) => PointSearchScreen(from: from)));

/// The search with one field, for the point of a saved address.
class PointSearchScreen extends ConsumerStatefulWidget {
  const PointSearchScreen({this.from, super.key});

  final GeoPoint? from;

  @override
  ConsumerState<PointSearchScreen> createState() => _PointSearchScreenState();
}

class _PointSearchScreenState extends ConsumerState<PointSearchScreen> {
  final _typed = TextEditingController();

  @override
  void dispose() {
    _typed.dispose();
    super.dispose();
  }

  Future<void> _pin() async {
    final place = await choosePointOnMap(
      context,
      label: Texts.of(context).point,
      from: widget.from,
    );
    if (mounted && place != null) {
      Navigator.of(context).pop(place);
    }
  }

  @override
  Widget build(BuildContext context) => _SearchFrame(
    fields: [
      SearchField(
        controller: _typed,
        hasFocusAtStart: true,
        label: Texts.of(context).point,
        onChanged: (text) => ref
            .read(placeSearchProvider.notifier)
            .type(text, () => positionOfSearch(ref)),
      ),
    ],
    choice: PlaceChoice(
      hasAddresses: false,
      onChosen: Navigator.of(context).pop,
      onPin: () => _pin().ignore(),
    ),
  );
}

/// Where the person is, for the order of the results: the own location, or the middle of the main map.
GeoPoint? positionOfSearch(WidgetRef ref) =>
    switch (ref.read(ownLocationStateProvider)) {
      OwnLocationFound(:final place) => place,
      _ => ref.read(tripPointsProvider.notifier).middle,
    };

class _SearchFrame extends StatelessWidget {
  const _SearchFrame({required this.fields, required this.choice});

  final List<Widget> fields;
  final Widget choice;

  @override
  Widget build(BuildContext context) => Scaffold(
    appBar: AppBar(title: Text(Texts.of(context).search)),
    body: SafeArea(
      child: Center(
        child: ConstrainedBox(
          constraints: const BoxConstraints(maxWidth: Sizes.form),
          child: Column(
            children: [
              Padding(
                padding: const EdgeInsetsDirectional.symmetric(
                  horizontal: Gaps.medium,
                  vertical: Gaps.small,
                ),
                child: Column(spacing: Gaps.small, children: fields),
              ),
              Expanded(child: choice),
            ],
          ),
        ),
      ),
    ),
  );
}
