import 'package:fake_async/fake_async.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_core/testing.dart';

import '../support.dart';

/// The four operations of a saved address and the two of the search, through the client and against the
/// played server (AC-23-k).
void main() {
  const place = GeoPoint(lat: 33.486291, lng: 36.247816);

  late PlayedPhone phone;
  late TaxiCore core;

  void play(void Function(FakeAsync time) test) => inOwnTime((time) {
    phone = PlayedPhone(AppKind.rider)..server.name = 'Layla';
    core = signIn(time, phone);
    test(time);
  });

  SavedAddressAnswer save(
    FakeAsync time,
    AddressType type, {
    String? description,
    String? id,
  }) => time.wait(
    core.client.saveAddress(
      SaveAddressBody(
        id: id ?? newIdentifier(),
        type: type,
        place: place,
        description: description,
      ),
    ),
  );

  List<SavedAddressAnswer> list(FakeAsync time) =>
      time.wait(core.client.listSavedAddresses()).items;

  Matcher refuses(String code) =>
      throwsA(isA<Refusal>().having((refusal) => refusal.code, 'code', code));

  test('an identifier is a UUID of version 4, and each one is new', () {
    final made = {for (var i = 0; i < 100; i++) newIdentifier()};
    expect(made, hasLength(100));
    expect(
      made,
      everyElement(
        matches(
          r'^[0-9a-f]{8}-[0-9a-f]{4}-4[0-9a-f]{3}-[89ab][0-9a-f]{3}-[0-9a-f]{12}$',
        ),
      ),
    );
  });

  test('an address is kept, read in its order, changed and deleted', () {
    play((time) {
      final first = save(time, AddressType.other, description: ' first ');
      final second = save(time, AddressType.other);
      final work = save(time, AddressType.work);
      final home = save(time, AddressType.home);
      expect(first.description, 'first');
      expect(
        [for (final address in list(time)) address.id],
        [home.id, work.id, second.id, first.id],
      );

      final changed = time.wait(
        core.client.changeSavedAddress(
          const ChangeSavedAddressBody(description: 'other'),
          id: home.id,
        ),
      );
      expect(changed.type, AddressType.home);
      expect(changed.place.lat, place.lat);
      expect(changed.description, 'other');

      time.wait<void>(core.client.deleteSavedAddress(id: home.id));
      expect(list(time), hasLength(3));
      expect(
        () => time.wait<void>(core.client.deleteSavedAddress(id: home.id)),
        refuses(ErrorCodes.notFound),
      );
    });
  });

  test('a repeat keeps one address, and answers as it stands', () {
    play((time) {
      final id = newIdentifier();
      save(time, AddressType.home, id: id, description: 'one');
      expect(
        save(time, AddressType.work, id: id, description: 'two').description,
        'one',
      );
      expect(list(time), hasLength(1));
    });
  });

  test('a second home and one above the limit are refused', () {
    play((time) {
      final home = save(time, AddressType.home);
      final other = save(time, AddressType.other);
      expect(
        () => save(time, AddressType.home),
        refuses(ErrorCodes.addressTypeTaken),
      );
      expect(
        () => time.wait(
          core.client.changeSavedAddress(
            const ChangeSavedAddressBody(type: AddressType.home),
            id: other.id,
          ),
        ),
        refuses(ErrorCodes.addressTypeTaken),
      );
      phone.server.mostAddresses = 2;
      expect(
        () => save(time, AddressType.work),
        refuses(ErrorCodes.addressLimitReached),
      );
      expect(
        [for (final address in list(time)) address.id],
        [home.id, other.id],
      );
      expect(
        () => save(time, AddressType.home, description: 'x' * 101),
        refuses(ErrorCodes.validationFailed),
      );
    });
  });

  test('the addresses go with the account', () {
    play((time) {
      save(time, AddressType.home);
      time
        ..wait(core.account.requestDeletionCode())
        ..wait<void>(core.account.deleteAccount(PlayedServer.rightCode));
      phone.server.name = 'Layla';
      enter(time, core);
      expect(list(time), isEmpty);
    });
  });

  test('a search and the name of a point say where and in what language', () {
    play((time) {
      const found = PlaceFound(name: 'a', description: 'b', place: place);
      phone.server
        ..find = ((text) =>
            PlacesFound(items: [if (text == 'ab') found], complete: true))
        ..nameOf = ((point, language) =>
            AddressFound(name: '${point.lat} $language', complete: true));
      expect(
        time.wait(core.client.searchPlaces(q: 'ab', lat: 1, lng: 2)).items,
        hasLength(1),
      );
      expect(time.wait(core.client.searchPlaces(q: 'x')).items, isEmpty);
      final asked = phone.server.of(Operations.searchPlaces);
      expect(asked.first.uri.queryParameters, {
        'q': 'ab',
        'lat': '1.0',
        'lng': '2.0',
      });
      expect(asked.last.uri.queryParameters, {'q': 'x'});
      expect(
        time.wait(core.client.findAddress(lat: 33.5, lng: 36.3)).name,
        '33.5 ar',
      );
    });
  });
}
