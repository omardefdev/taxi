import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:material_ui/material_ui.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_own_location/taxi_own_location.dart';
import 'package:taxi_rider/screens/address_screen.dart';
import 'package:taxi_rider/state/chosen_place.dart';
import 'package:taxi_rider/state/own_location.dart';
import 'package:taxi_rider/state/place_search.dart';
import 'package:taxi_rider/state/saved_addresses.dart';
import 'package:taxi_ui/taxi_ui.dart';

/// What stands below the fields of a search (PLAN-23 section 3.11): the way to the pin, the own location and
/// the saved addresses, which a failure of the search never takes away, and the results.
class PlaceChoice extends ConsumerWidget {
  const PlaceChoice({
    required this.onChosen,
    required this.onPin,
    this.hasAddresses = true,
    super.key,
  });

  final ValueChanged<ChosenPlace> onChosen;
  final VoidCallback onPin;

  /// Whether the saved addresses can be chosen here.
  final bool hasAddresses;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final texts = Texts.of(context);
    final location = ref.watch(ownLocationStateProvider);
    final search = ref.watch(placeSearchProvider);
    return ListView(
      padding: const EdgeInsetsDirectional.symmetric(
        horizontal: Gaps.medium,
        vertical: Gaps.small,
      ),
      children: [
        _Way(
          icon: Icons.push_pin_outlined,
          title: texts.chooseOnMap,
          onTap: onPin,
        ),
        // One that is known only about would send the car to another street.
        if (location is OwnLocationFound && location.isPrecise)
          _Way(
            icon: Icons.my_location,
            title: texts.ownLocation,
            onTap: () => onChosen(PlaceOfPhone(location.place)),
          ),
        if (!search.isEmpty) ..._results(texts, ref, search),
        if (hasAddresses) _Addresses(onChosen: onChosen),
      ],
    );
  }

  List<Widget> _results(Texts texts, WidgetRef ref, SearchState search) {
    final found = search.found;
    return [
      if (search.isAsking)
        LinearProgressIndicator(semanticsLabel: texts.loading),
      if (search.failure case final failure?)
        FailureNotice(
          failure,
          onTryAgain: ref.read(placeSearchProvider.notifier).again,
        ),
      if (found != null) ...[
        if (!found.complete)
          Notice(
            title: texts.searchNotAvailable,
            text: texts.searchNotAvailableText,
            icon: Icons.search_off,
          )
        else if (found.items.isEmpty && !search.isAsking)
          Notice(
            title: texts.nothingFound,
            text: texts.nothingFoundText,
            icon: Icons.search_off,
          ),
        for (final item in found.items)
          _Result(PlaceOnMap.found(item), onChosen: onChosen),
      ],
    ];
  }
}

/// A result, which can be chosen, and saved as an address.
class _Result extends StatelessWidget {
  const _Result(this.place, {required this.onChosen});

  final PlaceOnMap place;
  final ValueChanged<ChosenPlace> onChosen;

  @override
  Widget build(BuildContext context) {
    final texts = Texts.of(context);
    return _Way(
      icon: Icons.place_outlined,
      title: DirectionOfText.own(place.titleIn(texts)),
      detail: place.detailIn(texts),
      onTap: () => onChosen(place),
      trailing: IconButton(
        icon: const Icon(Icons.bookmark_add_outlined),
        tooltip: texts.saveAddress,
        onPressed: () => showAddressForm(context, place: place),
      ),
    );
  }
}

class _Addresses extends ConsumerWidget {
  const _Addresses({required this.onChosen});

  final ValueChanged<ChosenPlace> onChosen;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final texts = Texts.of(context);
    final read = ref.watch(savedAddressesProvider);
    final addresses = read.value ?? const <SavedAddressAnswer>[];
    // The search says it already when the phone has no connection.
    final isSaid = ref.watch(placeSearchProvider).failure != null;
    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: [
        if (read
            case AsyncValue(isLoading: false, hasValue: false, :final error?)
            when !isSaid)
          FailureNotice(
            error,
            onTryAgain: () => ref.invalidate(savedAddressesProvider),
          ),
        if (addresses.isNotEmpty)
          Padding(
            padding: const EdgeInsetsDirectional.only(top: Gaps.small),
            child: Semantics(
              header: true,
              child: Text(
                texts.savedAddresses,
                style: Theme.of(context).textTheme.titleMedium,
              ),
            ),
          ),
        for (final address in addresses)
          Builder(
            builder: (context) {
              final place = PlaceOfAddress(address);
              return _Way(
                icon: iconOfAddress(address.type),
                title: DirectionOfText.own(place.titleIn(texts)),
                detail: place.detailIn(texts),
                onTap: () => onChosen(place),
              );
            },
          ),
      ],
    );
  }
}

/// One way to a point.
class _Way extends StatelessWidget {
  const _Way({
    required this.icon,
    required this.title,
    required this.onTap,
    this.detail,
    this.trailing,
  });

  final IconData icon;
  final String title;
  final String? detail;
  final VoidCallback onTap;
  final Widget? trailing;

  @override
  Widget build(BuildContext context) => ListTile(
    contentPadding: EdgeInsetsDirectional.zero,
    minTileHeight: Sizes.touch,
    leading: Icon(icon),
    title: Text(title),
    subtitle: switch (detail) {
      final detail? => Text(DirectionOfText.own(detail)),
      null => null,
    },
    trailing: trailing,
    onTap: onTap,
  );
}

IconData iconOfAddress(AddressType type) => switch (type) {
  AddressType.home => Icons.home_outlined,
  AddressType.work => Icons.work_outline,
  AddressType.other || AddressType.unknown => Icons.bookmark_outline,
};
