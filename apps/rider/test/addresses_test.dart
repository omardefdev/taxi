import 'package:flutter_test/flutter_test.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_core/testing.dart';
import 'package:taxi_maps/testing.dart';
import 'package:taxi_rider/screens/address_screen.dart';
import 'package:taxi_rider/screens/addresses_screen.dart';
import 'package:taxi_ui/taxi_ui.dart';
import 'package:taxi_ui/testing.dart';

import 'played_rider_app.dart';

/// The saved addresses of the rider (S-R-13, AC-23-s).
void main() {
  const cafe = PlayedRiderApp.cafe;
  const description = PlayedRiderApp.description;

  for (final language in AppLanguage.values) {
    group('in ${language.name}', () {
      late PlayedRiderApp app;

      PlayedRiderApp play(WidgetTester tester) {
        app = PlayedRiderApp(tester);
        preparePhone(app, language);
        return app..knowPlaces();
      }

      List<SavedAddressAnswer> kept() => app.server.addresses;

      Finder title(String text) => find.text(PlayedRiderApp.isolated(text));

      Future<void> describe(WidgetTester tester, String text) async {
        await tester.enterText(app.field(app.texts.addressDescription), text);
        await tester.pump();
      }

      /// The form of a new address at the cafe.
      Future<void> openNew(WidgetTester tester) async {
        await app.openAddresses();
        await app.tap(app.texts.addAddress);
        await app.search(app.texts.point);
        await app.tap(PlayedRiderApp.isolated(cafe.name));
        expect(find.text(app.texts.newAddress), findsOneWidget);
      }

      testWidgets('the list has the home, the work and the others', (
        tester,
      ) async {
        play(tester)
          ..keepAddress(AddressType.other, description: description)
          ..keepAddress(AddressType.other)
          ..keepAddress(AddressType.work, description: 'الطابق الثالث')
          ..keepAddress(AddressType.home);
        await app.enter();
        await app.openAddresses();

        double at(String text) => tester.getTopLeft(title(text).first).dy;
        expect(at(app.texts.homeAddress), lessThan(at(app.texts.workAddress)));
        expect(at(app.texts.workAddress), lessThan(at(description)));
        expect(title('الطابق الثالث'), findsOneWidget);
        // The word of the rider is the title of another address, and its type stands below.
        expect(title(app.texts.otherAddress), findsNWidgets(2));
        await app.stop();
      });

      testWidgets('an empty list has the way to the first one', (tester) async {
        play(tester);
        await app.enter();
        await openNew(tester);
        await app.tap(app.texts.homeAddress);
        await describe(tester, '  $description ');
        await app.tap(app.texts.saveAddress);

        final SavedAddressAnswer(:type, :place, description: word) =
            kept().single;
        expect(type, AddressType.home);
        expect(place.lat, cafe.place.lat);
        expect(word, description);
        expect(find.text(app.texts.addressSaved), findsOneWidget);
        expect(find.byType(AddressesScreen), findsOneWidget);
        expect(title(app.texts.homeAddress), findsOneWidget);
        expect(find.text(app.texts.noAddresses), findsNothing);
        await app.stop();
      });

      testWidgets('a new home replaces the old one when the rider wants it', (
        tester,
      ) async {
        play(tester).keepAddress(AddressType.home);
        final old = kept().single;
        await app.enter();
        await openNew(tester);
        await app.tap(app.texts.homeAddress);
        await app.tap(app.texts.saveAddress);
        expect(find.text(app.texts.replaceAddress), findsOneWidget);
        await app.tap(app.texts.keepOld);
        expect(kept().single, same(old));
        expect(find.byType(AddressScreen), findsOneWidget);
        expect(app.server.of(Operations.saveAddress), isEmpty);

        await app.tap(app.texts.saveAddress);
        await app.tap(app.texts.replace);
        expect(kept().single.id, old.id);
        expect(kept().single.type, AddressType.home);
        expect(kept().single.place.lat, cafe.place.lat);
        expect(app.server.of(Operations.saveAddress), isEmpty);
        expect(find.byType(AddressesScreen), findsOneWidget);
        await app.stop();
      });

      testWidgets('it asks too when only the server knows of the old one', (
        tester,
      ) async {
        play(tester);
        await app.enter();
        await openNew(tester);
        // Another phone of the rider was faster.
        app.keepAddress(AddressType.work);
        await app.tap(app.texts.workAddress);
        await app.tap(app.texts.saveAddress);
        expect(find.text(app.texts.replaceAddress), findsOneWidget);
        await app.tap(app.texts.replace);
        expect(kept().single.place.lat, cafe.place.lat);
        await app.stop();
      });

      testWidgets('a change of each part', (tester) async {
        play(tester).keepAddress(AddressType.other, description: description);
        await app.enter();
        await app.openAddresses();
        await app.tapSign(app.texts.changeAddress);
        await tester.pumpAndSettle();
        // The app asks what the point is called.
        expect(title(PlayedRiderApp.street.name!), findsOneWidget);
        await app.tap(app.texts.changePoint);
        await app.tap(app.texts.chooseOnMap);
        expect(app.map.start!.place.lat, PlayedRiderApp.house.lat);
        await app.movePinTo(PlayedMapApp.endPlace);
        await app.tap(app.texts.takePoint);
        await app.tap(app.texts.workAddress);
        await describe(tester, '');
        await app.tap(app.texts.saveAddress);

        final SavedAddressAnswer(:type, :place, description: word) =
            kept().single;
        expect(type, AddressType.work);
        expect(place.lat, PlayedMapApp.endPlace.lat);
        expect(word, isEmpty);
        await app.stop();
      });

      testWidgets('another address becomes the home, and one home is left', (
        tester,
      ) async {
        play(tester)
          ..keepAddress(AddressType.home, place: cafe.place)
          ..keepAddress(AddressType.other, description: description);
        final home = kept().first;
        await app.enter();
        await app.openAddresses();
        await tester.tap(find.byTooltip(app.texts.changeAddress).last);
        await tester.pumpAndSettle();
        await app.tap(app.texts.homeAddress);
        await app.tap(app.texts.saveAddress);
        await app.tap(app.texts.replace);
        expect(kept().single.id, home.id);
        expect(kept().single.description, description);
        expect(kept().single.place.lat, PlayedRiderApp.house.lat);
        await app.stop();
      });

      testWidgets('a refused description has the words of the server', (
        tester,
      ) async {
        play(tester);
        await app.enter();
        await openNew(tester);
        await describe(tester, 'ن' * 101);
        await app.tap(app.texts.saveAddress);
        expect(
          find.textContaining(
            language == AppLanguage.arabic ? 'من 0 إلى 100' : '0 to 100',
          ),
          findsOneWidget,
        );
        expect(find.byType(FailureNotice), findsNothing);
        expect(kept(), isEmpty);
        await describe(tester, description);
        await app.tap(app.texts.saveAddress);
        expect(kept(), hasLength(1));
        await app.stop();
      });

      testWidgets('the limit has the words of the server', (tester) async {
        play(tester).keepAddress(AddressType.home);
        app.server.mostAddresses = 1;
        await app.enter();
        await openNew(tester);
        await app.tap(app.texts.saveAddress);
        final words = playedTexts[ErrorCodes.addressLimitReached]!;
        final isArabic = language == AppLanguage.arabic;
        expect(
          find.text(isArabic ? words.title.$1 : words.title.$2),
          findsOneWidget,
        );
        expect(
          find.textContaining(isArabic ? 'المحفوظة هو 1.' : 'addresses is 1.'),
          findsOneWidget,
        );
        expect(kept(), hasLength(1));
        await app.stop();
      });

      testWidgets('a repeat after a lost answer keeps one address', (
        tester,
      ) async {
        play(tester);
        await app.enter();
        await openNew(tester);
        await describe(tester, 'الكلمة الأولى');
        app.server.instead[Operations.saveAddress] = (request) {
          app.server.addresses.add(
            SavedAddressAnswer(
              id: SaveAddressBody.fromJson(request.body).id,
              type: AddressType.other,
              place: cafe.place,
              description: 'الكلمة الأولى',
              createdAt: DateTime.utc(2027),
              changedAt: DateTime.utc(2027),
            ),
          );
          return request.refuse(ErrorCodes.temporarilyUnavailable);
        };
        await app.tap(app.texts.saveAddress);
        expect(find.byType(FailureNotice), findsOneWidget);
        app.server.instead.clear();
        await describe(tester, description);
        await app.tap(app.texts.saveAddress);

        expect(kept().single.description, description);
        final ids = {
          for (final request in app.server.of(Operations.saveAddress))
            SaveAddressBody.fromJson(request.body).id,
        };
        expect(ids, hasLength(1));
        await app.stop();
      });

      testWidgets('a deletion asks once', (tester) async {
        play(tester).keepAddress(AddressType.home);
        await app.enter();
        await app.openAddresses();
        await app.tapSign(app.texts.deleteAddress);
        await app.tap(app.texts.cancel);
        expect(kept(), hasLength(1));
        expect(app.server.of(Operations.deleteSavedAddress), isEmpty);

        await app.tapSign(app.texts.deleteAddress);
        await app.tap(app.texts.delete);
        expect(kept(), isEmpty);
        expect(find.text(app.texts.noAddresses), findsOneWidget);
        expect(find.text(app.texts.addressDeleted), findsOneWidget);
        await app.stop();
      });

      testWidgets('an address that is gone already counts as deleted', (
        tester,
      ) async {
        play(tester).keepAddress(AddressType.home);
        await app.enter();
        await app.openAddresses();
        kept().clear();
        await app.tapSign(app.texts.deleteAddress);
        await app.tap(app.texts.delete);
        expect(find.byType(FailureNotice), findsNothing);
        expect(find.text(app.texts.noAddresses), findsOneWidget);
        await app.stop();
      });

      testWidgets('a failure keeps what was read, and tries again', (
        tester,
      ) async {
        play(tester).keepAddress(AddressType.home);
        await app.enter();
        app.server.isOnline = false;
        await app.openAddresses();
        expect(find.text(app.texts.noConnection), findsOneWidget);
        expect(find.text(app.texts.noAddresses), findsNothing);
        app.server.isOnline = true;
        await app.tap(app.texts.tryAgain);
        expect(title(app.texts.homeAddress), findsOneWidget);

        app.server.isOnline = false;
        await app.tapSign(app.texts.deleteAddress);
        await app.tap(app.texts.delete);
        expect(find.text(app.texts.noConnection), findsOneWidget);
        expect(title(app.texts.homeAddress), findsOneWidget);
        expect(kept(), hasLength(1));
        await app.stop();
      });
    });
  }
}
