import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:material_ui/material_ui.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_rider/components/place_choice.dart';
import 'package:taxi_rider/components/question.dart';
import 'package:taxi_rider/screens/address_screen.dart';
import 'package:taxi_rider/state/chosen_place.dart';
import 'package:taxi_rider/state/saved_addresses.dart';
import 'package:taxi_ui/taxi_ui.dart';

/// The saved addresses of the rider, «العناوين المحفوظة» (S-R-13).
class AddressesScreen extends ConsumerStatefulWidget {
  const AddressesScreen({super.key});

  @override
  ConsumerState<AddressesScreen> createState() => _AddressesScreenState();
}

class _AddressesScreenState extends ConsumerState<AddressesScreen>
    with Sending {
  Future<void> _delete(SavedAddressAnswer address) async {
    final texts = Texts.of(context);
    final isWanted = await ask(
      context,
      title: texts.deleteAddress,
      text: texts.deleteAddressText,
      yes: texts.delete,
      no: texts.cancel,
    );
    if (!isWanted || !mounted) {
      return;
    }
    await send(() async {
      await ref.read(savedAddressesProvider.notifier).delete(address.id);
      if (mounted) {
        showShortMessage(context, texts.addressDeleted);
      }
    });
  }

  @override
  Widget build(BuildContext context) {
    forgetFailureWithLanguage();
    ref.listen(languageProvider, (_, _) {
      // The words of a failure have the language of their request.
      if (ref.read(savedAddressesProvider).hasError) {
        ref.invalidate(savedAddressesProvider);
      }
    });
    final texts = Texts.of(context);
    final read = ref.watch(savedAddressesProvider);
    void readAgain() => ref.invalidate(savedAddressesProvider);
    return ScreenFrame(
      title: texts.savedAddresses,
      children: [
        // What was read before stays, and the notice stands above it.
        if (read case AsyncValue(
          isLoading: false,
          hasValue: true,
          :final error?,
        ))
          FailureNotice(error, onTryAgain: readAgain),
        LoadedPart<List<SavedAddressAnswer>>(
          value: read,
          onTryAgain: readAgain,
          builder: (context, addresses) => addresses.isEmpty
              ? Notice(
                  title: texts.noAddresses,
                  text: texts.noAddressesText,
                  icon: Icons.bookmark_outline,
                )
              : Column(
                  children: [
                    for (final address in addresses)
                      _Address(
                        address,
                        onDelete: isSending ? null : () => _delete(address),
                      ),
                  ],
                ),
        ),
        if (failure case final failure?) FailureNotice(failure),
        MainButton(
          label: texts.addAddress,
          onPressed: () => showAddressForm(context),
        ),
      ],
    );
  }
}

class _Address extends StatelessWidget {
  const _Address(this.address, {required this.onDelete});

  final SavedAddressAnswer address;
  final VoidCallback? onDelete;

  @override
  Widget build(BuildContext context) {
    final texts = Texts.of(context);
    final place = PlaceOfAddress(address);
    return ListTile(
      contentPadding: EdgeInsetsDirectional.zero,
      minTileHeight: Sizes.touch,
      leading: Icon(iconOfAddress(address.type)),
      title: Text(DirectionOfText.own(place.titleIn(texts))),
      subtitle: switch (place.detailIn(texts)) {
        final detail? => Text(DirectionOfText.own(detail)),
        null => null,
      },
      trailing: Row(
        mainAxisSize: MainAxisSize.min,
        children: [
          IconButton(
            icon: const Icon(Icons.edit_outlined),
            tooltip: texts.changeAddress,
            onPressed: () => showAddressForm(context, address: address),
          ),
          IconButton(
            icon: const Icon(Icons.delete_outline),
            tooltip: texts.deleteAddress,
            onPressed: onDelete,
          ),
        ],
      ),
    );
  }
}
