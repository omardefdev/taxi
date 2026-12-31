import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:material_ui/material_ui.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_rider/components/point_row.dart';
import 'package:taxi_rider/components/question.dart';
import 'package:taxi_rider/screens/search_screen.dart';
import 'package:taxi_rider/state/chosen_place.dart';
import 'package:taxi_rider/state/place_names.dart';
import 'package:taxi_rider/state/saved_addresses.dart';
import 'package:taxi_ui/taxi_ui.dart';

/// Lets a person keep [place] as an address, or change [address]. Without both he chooses the point first.
Future<void> showAddressForm(
  BuildContext context, {
  ChosenPlace? place,
  SavedAddressAnswer? address,
}) async {
  final chosen =
      place ??
      (address == null
          ? await choosePoint(context)
          : PlaceOnMap(address.place, isUnderPin: true));
  if (chosen != null && context.mounted) {
    await Navigator.of(context).push(
      MaterialPageRoute<void>(
        builder: (_) => AddressScreen(place: chosen, address: address),
      ),
    );
  }
}

/// The form of a saved address (S-R-13): its point, its type and its description.
class AddressScreen extends ConsumerStatefulWidget {
  const AddressScreen({required this.place, this.address, super.key});

  final ChosenPlace place;

  /// Null is a new one.
  final SavedAddressAnswer? address;

  @override
  ConsumerState<AddressScreen> createState() => _AddressScreenState();
}

class _AddressScreenState extends ConsumerState<AddressScreen> with Sending {
  late ChosenPlace _place = widget.place;
  late AddressType _type = widget.address?.type ?? AddressType.other;
  late final _description = TextEditingController(
    text: widget.address?.description,
  );

  /// The app gives a new address its identifier when the person sends it the first time, and every repeat
  /// has the same one.
  String? _identifier;

  @override
  void initState() {
    super.initState();
    if (widget.address != null) {
      _namePoint().ignore();
    }
  }

  @override
  void dispose() {
    _description.dispose();
    super.dispose();
  }

  /// An address keeps no name of its point, so the app asks for it.
  Future<void> _namePoint() async {
    final asked = _place;
    final named = await ref.read(placeNamesProvider).of(asked.point);
    if (mounted && identical(_place, asked)) {
      setState(() => _place = named);
    }
  }

  Future<void> _changePoint() async {
    final place = await choosePoint(context, from: _place.point);
    if (mounted && place != null) {
      setState(() => _place = place);
    }
  }

  Future<void> _save() async {
    await _send(_old());
    // The app did not know of the old one, for example because the list had not come.
    if (mounted && _isTaken) {
      await send(() async {
        ref.invalidate(savedAddressesProvider);
        await ref.read(savedAddressesProvider.future);
      });
      if (mounted && failure == null) {
        await _send(_old());
      }
    }
  }

  bool get _isTaken => switch (failure) {
    Refusal(:final code) => code == ErrorCodes.addressTypeTaken,
    _ => false,
  };

  /// The other address of the chosen type, when a rider keeps one of it.
  SavedAddressAnswer? _old() => _type == AddressType.other
      ? null
      : ref
            .read(savedAddressesProvider)
            .value
            ?.where(
              (known) => known.type == _type && known.id != widget.address?.id,
            )
            .firstOrNull;

  /// Sends the form, and asks first when it takes the place of [old].
  Future<void> _send(SavedAddressAnswer? old) async {
    final texts = Texts.of(context);
    if (old != null &&
        !await ask(
          context,
          title: texts.replaceAddress,
          text: texts.replaceAddressText(typeName(texts, _type)),
          yes: texts.replace,
          no: texts.keepOld,
        )) {
      return;
    }
    if (mounted) {
      await send(() async {
        await _keep(old);
        if (mounted) {
          showShortMessage(context, texts.addressSaved);
          Navigator.of(context).pop();
        }
      });
    }
  }

  Future<void> _keep(SavedAddressAnswer? old) async {
    final addresses = ref.read(savedAddressesProvider.notifier);
    final before = widget.address;
    final description = _description.text.trim();
    if (old != null) {
      // One home remains, with its identifier (PLAN-23 section 3.2).
      await addresses.change(
        old.id,
        ChangeSavedAddressBody(place: _place.point, description: description),
      );
      if (before != null) {
        await addresses.delete(before.id);
      }
    } else if (before != null) {
      await addresses.change(
        before.id,
        ChangeSavedAddressBody(
          type: _type,
          place: _place.point,
          description: description,
        ),
      );
    } else {
      await addresses.save(
        SaveAddressBody(
          id: _identifier ??= newIdentifier(),
          type: _type,
          place: _place.point,
          description: description,
        ),
      );
    }
  }

  @override
  Widget build(BuildContext context) {
    forgetFailureWithLanguage();
    // The question about an old home needs them.
    ref.watch(savedAddressesProvider);
    final texts = Texts.of(context);
    final refused = switch (failure) {
      Refusal(:final problem) =>
        problem.errors?['description']?.firstOrNull?.message,
      _ => null,
    };
    return ScreenFrame(
      title: widget.address == null ? texts.newAddress : texts.changeAddress,
      children: [
        PointRow(
          label: texts.point,
          icon: Icons.place_outlined,
          place: _place,
          whenEmpty: texts.pointOnMap,
        ),
        OutlinedButton(
          onPressed: isSending ? null : _changePoint,
          child: Text(texts.changePoint),
        ),
        Semantics(
          header: true,
          child: Text(
            texts.addressType,
            style: Theme.of(context).textTheme.titleMedium,
          ),
        ),
        RadioGroup<AddressType>(
          groupValue: _type,
          onChanged: (type) => setState(() {
            _type = type!;
            failure = null;
          }),
          child: Column(
            children: [
              for (final type in const [
                AddressType.home,
                AddressType.work,
                AddressType.other,
              ])
                RadioListTile(
                  value: type,
                  contentPadding: EdgeInsetsDirectional.zero,
                  title: Text(typeName(texts, type)),
                ),
            ],
          ),
        ),
        TextField(
          controller: _description,
          enabled: !isSending,
          textInputAction: TextInputAction.done,
          // The word of a person for a place stays out of the memory of the keyboard.
          enableIMEPersonalizedLearning: false,
          onChanged: (_) => setState(() => failure = null),
          decoration: InputDecoration(
            labelText: texts.addressDescription,
            helperText: texts.addressDescriptionText,
            errorText: refused,
          ),
        ),
        if (failure case final failure? when refused == null)
          FailureNotice(failure),
        MainButton(
          label: texts.saveAddress,
          isBusy: isSending,
          onPressed: _save,
        ),
      ],
    );
  }
}
