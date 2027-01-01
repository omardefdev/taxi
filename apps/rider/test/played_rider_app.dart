import 'dart:math';

import 'package:flutter_riverpod/misc.dart' show Override;
import 'package:flutter_test/flutter_test.dart';
import 'package:material_ui/material_ui.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_core/testing.dart';
import 'package:taxi_maps/taxi_maps.dart';
import 'package:taxi_maps/testing.dart';
import 'package:taxi_own_location/taxi_own_location.dart';
import 'package:taxi_own_location/testing.dart';
import 'package:taxi_rider/components/service_choice.dart';
import 'package:taxi_rider/rider_app.dart';
import 'package:taxi_rider/state/own_location.dart';
import 'package:taxi_rider/state/place_names.dart';
import 'package:taxi_rider/state/place_search.dart';
import 'package:taxi_ui/taxi_ui.dart';
import 'package:taxi_ui/testing.dart';

/// A test of the app in each language.
void testInBoth(String name, Future<void> Function(PlayedRiderApp app) body) {
  for (final language in AppLanguage.values) {
    testWidgets('$name, in ${language.name}', (tester) async {
      final app = PlayedRiderApp(tester);
      preparePhone(app, language);
      await body(app);
      await app.stop();
    });
  }
}

/// The app of the rider on a phone that the test plays, with its map and its location.
final class PlayedRiderApp extends PlayedMapApp {
  PlayedRiderApp(WidgetTester tester) : super(tester, riderApp);

  static const name = 'ليلى حداد';

  /// Where the phone is. Like every place and every name here it is invented.
  static const here = GeoPoint(lat: 33.541927, lng: 36.262841);

  /// What the search finds for [query], with a description and without one.
  static const query = 'تجريبي';
  static const cafe = PlaceFound(
    name: 'مقهى تجريبي',
    description: 'شارع لا وجود له',
    place: GeoPoint(lat: 33.509418, lng: 36.287953),
  );
  static const park = PlaceFound(
    name: 'حديقة من تجريبي',
    place: GeoPoint(lat: 33.521637, lng: 36.309274),
  );

  /// On the way of a driver to the pickup point, and on the way to [cafe].
  static const farAway = GeoPoint(lat: 33.526483, lng: 36.264719);
  static const nearby = GeoPoint(lat: 33.526915, lng: 36.279436);
  static const onRoad = GeoPoint(lat: 33.518206, lng: 36.289467);

  /// A saved address, and the word of its rider.
  static const house = GeoPoint(lat: 33.486291, lng: 36.247816);
  static const description = 'بيت الاختبار';

  /// What the server calls a point under a pin.
  static const street = AddressFound(
    name: 'طريق مخترع',
    description: 'حي مخترع',
    complete: true,
  );

  /// Nobody was asked for the location yet, until a test says something else.
  final PlayedOwnLocationSource location = PlayedOwnLocationSource();

  /// Also what was typed before the server had it, or after a deletion, the text of a document, and
  /// every place with its words.
  @override
  List<String> get secrets => [
    ...super.secrets,
    name,
    query,
    description,
    street.name!,
    street.description!,
    for (final found in const [cafe, park]) ...[found.name, ?found.description],
    for (final GeoPoint(:lat, :lng) in [
      here,
      house,
      cafe.place,
      park.place,
    ]) ...['$lat', '$lng'],
    ...server.trips.secrets,
    for (final PlayedDocument(:arabic, :english) in server.documents.values)
      for (final text in [arabic, english]) ...text.split('\n\n'),
  ];

  @override
  List<Override> get overrides => [
    ...super.overrides,
    ownLocationSourceProvider.overrideWithValue(location),
  ];

  @override
  Future<void> openAccount() => openProfile();

  MainButton get button => tester.widget(find.byType(MainButton));

  /// Presses the one button that leads on.
  Future<void> press() async {
    final target = find.byType(MainButton);
    await tester.ensureVisible(target);
    await tester.pumpAndSettle();
    await tester.tap(target);
    await tester.pumpAndSettle();
  }

  Future<void> typeName(String typed) async {
    await tester.enterText(find.byType(EditableText), typed);
    await tester.pump();
  }

  Future<void> giveName([String typed = name]) async {
    await typeName(typed);
    await tap(texts.goOn);
  }

  /// Agrees to the document on the screen.
  Future<void> agree() => tap(texts.accept);

  /// Signs a rider in who said the name and accepted [accepted] on another day.
  Future<void> continueRegistration({
    String? name = name,
    List<DocumentType> accepted = const [],
  }) async {
    server
      ..name = name
      ..accountState = AccountState.registering
      ..accepted.addAll({for (final type in accepted) type: 1});
    await start();
    await signIn();
  }

  /// Signs a rider in who is registered.
  Future<void> enter() async {
    server.name = name;
    await start();
    await signIn();
  }

  Future<void> openProfile() => tapSign(texts.profile);

  Future<void> openAddresses() => tapSign(texts.savedAddresses);

  /// The phone may be read, and says where it is.
  Future<void> findHere({double accuracyMetres = 8}) async {
    location.find(here.lat, here.lng, accuracyMetres: accuracyMetres);
    await rest();
  }

  /// The rider moves the map until the pin stands over [place].
  Future<void> movePinTo(GeoPoint place) async {
    map.restOver(place);
    await rest();
  }

  /// So long that the name of a point is there.
  Future<void> rest() async {
    await tester.pumpAndSettle();
    await tester.pump(PinNaming.pause);
    await tester.pumpAndSettle();
  }

  /// So long that the app has repeated a question without an answer, and gives it up.
  Future<void> giveUp() async {
    await tester.pump(const Duration(milliseconds: 500));
    await tester.pump(const Duration(milliseconds: 1500));
    await tester.pumpAndSettle();
  }

  Finder field(String label) => find.widgetWithText(TextField, label);

  /// Types into the field with this label, and waits for the answer.
  Future<void> search(String label, [String typed = query]) async {
    await tester.enterText(field(label), typed);
    await tester.pump(PlaceSearch.pause);
    await tester.pumpAndSettle();
  }

  /// What the server finds and calls the points, as most tests want it.
  void knowPlaces() => server
    ..find = ((_) => const PlacesFound(items: [cafe, park], complete: true))
    ..nameOf = ((_, _) => street);

  /// The rider kept these before the test.
  void keepAddress(
    AddressType type, {
    String description = '',
    GeoPoint place = house,
  }) => server.addresses.add(
    SavedAddressAnswer(
      id: '00000000-0000-4000-8000-00000000000${server.addresses.length}',
      type: type,
      place: place,
      description: description,
      createdAt: DateTime.utc(2027),
      changedAt: DateTime.utc(2027),
    ),
  );

  /// Both trip points, by the pin and by the search.
  Future<void> chooseBoth() async {
    knowPlaces();
    await enter();
    await movePinTo(PlayedMapApp.startPlace);
    await tap(texts.whereTo);
    await search(texts.destination);
    await tap(isolated(cafe.name));
  }

  /// Whether a press of the rider would request a trip now.
  bool get canRequest {
    final button = tester.widget<MainButton>(
      find.descendant(
        of: find.byType(RequestButton),
        matching: find.byType(MainButton),
      ),
    );
    return button.onPressed != null && !button.isBusy;
  }

  /// So long that a screen has come, while something on it moves on and on.
  Future<void> wait() async {
    for (var i = 0; i < 20; i++) {
      await tester.pump(const Duration(milliseconds: 50));
    }
  }

  /// How often the app asked for an estimate.
  int get estimates => server.of(Operations.estimateFares).length;

  /// Requests a trip with the first service type. Then the app shows the place of the trip.
  Future<PlayedTrip> requestTrip() async {
    await chooseBoth();
    await tap(texts.requestTrip);
    return server.trips.all.single;
  }

  /// Requests a trip that a driver takes, who is [at] a place or nowhere yet.
  Future<PlayedTrip> rideWith({
    PlayedDriver driver = PlayedDriver.first,
    GeoPoint? at = farAway,
  }) async {
    final trip = await requestTrip();
    server.trips.accept(trip, driver: driver, at: at);
    await tester.pumpAndSettle();
    return trip;
  }

  /// A trip with a driver after its arrival, in the ride, before the payment or after it.
  Future<PlayedTrip> rideTo(
    TripState state, {
    FinalFareAnswer fare = playedFinalFare,
    Money? received,
  }) async {
    final trip = await rideWith();
    final trips = server.trips;
    for (final (reached, move) in [
      (TripState.arrived, () => trips.arrive(trip)),
      (TripState.inProgress, () => trips.start(trip)),
      (TripState.awaitingPayment, () => trips.end(trip, fare: fare)),
      (TripState.completed, () => trips.complete(trip, received: received)),
    ]) {
      move();
      await tester.pumpAndSettle();
      if (reached == state) {
        return trip;
      }
    }
    throw ArgumentError.value(state);
  }

  PlayedTrips get trips => server.trips;

  /// The driver is at [place] now, and the rider hears of it.
  Future<void> drive(
    PlayedTrip trip,
    GeoPoint place, {
    double? direction,
  }) async {
    trips.driveTo(trip, place, direction: direction);
    await tester.pumpAndSettle();
  }

  /// A place so many metres to the north and to the east of another one.
  static GeoPoint beside(GeoPoint place, {double north = 0, double east = 0}) =>
      GeoPoint(
        lat: place.lat + north / 111320,
        lng: place.lng + east / (111320 * cos(place.lat * pi / 180)),
      );

  /// The vehicle of the driver on the map.
  MapMarker? get vehicle => map.markers![MarkerKind.vehicle.name];

  /// How often the app read a trip, and how often it asked for a way.
  int get readings => server.of(Operations.getTrip).length;
  int get routes => server.of(Operations.findRoute).length;

  /// The code on the screen.
  Finder codeOf(PlayedTrip trip) => find.text(trip.code!);

  /// A text that may have several styles.
  static Finder withText(String text) =>
      find.textContaining(text, findRichText: true);

  /// Opens «إلغاء الرحلة».
  Future<void> openCancellation() => tap(texts.cancelTrip);

  /// Presses the star with this number.
  Future<void> giveStars(int count) => tapSign(texts.starsOfFive(count));

  /// The rider requested this trip before the test, on this phone or on another one.
  PlayedTrip keepTrip({PlayedServiceType? type}) => server.trips.add(
    type ?? server.trips.types.first,
    pickup: PlayedMapApp.startPlace,
    destination: cafe.place,
  );

  /// The way back of the phone itself.
  Future<void> goBack() async {
    await tester.binding.handlePopRoute();
    await rest();
  }

  /// The whole screen in words, in its order.
  List<String> get words => [
    for (final text in tester.widgetList<Text>(find.byType(Text))) ?text.data,
  ];

  /// Text of a person stands between two signs that nobody sees.
  static String isolated(String text) => DirectionOfText.own(text);

  Future<void> openDeletion() => tap(texts.deleteAccount);

  /// Staff block the account, and the app hears of it at the next request.
  Future<void> beBlocked() async {
    await enter();
    server.isBlocked = true;
    await start();
  }

  Future<void> typeDeletionCode([String typed = PlayedServer.rightCode]) async {
    await tester.enterText(find.byType(CodeField), typed);
    await tester.pump();
    await tap(texts.deleteForGood);
  }
}

/// Every screen of the app of the rider in the states that look different.
final List<PlayedScreen> riderScreens = [
  ...playedScreens(riderApp.app),
  _screen('home-named', (app) async {
    app.knowPlaces();
    await app.enter();
    await app.movePinTo(PlayedMapApp.startPlace);
  }),
  _screen('home-location-refused', (app) async {
    await app.enter();
    await app.tap(app.texts.allowLocation);
    app.location.answer(OwnLocationBlock.refusedForGood);
    await app.tester.pumpAndSettle();
  }),
  _screen('home-location-off', (app) async {
    app.location.block = OwnLocationBlock.switchedOff;
    await app.enter();
  }),
  _screen('home-location-awaited', (app) async {
    app.location.block = null;
    await app.enter();
  }),
  _screen('home-location', (app) async {
    app.knowPlaces();
    app.location.block = null;
    await app.enter();
    await app.findHere();
  }),
  _screen('home-location-about', (app) async {
    app.location.block = null;
    await app.enter();
    await app.findHere(accuracyMetres: 1500);
  }),
  _screen('home-map-loading', (app) async {
    app.map.isReachable = false;
    await app.enter();
    await app.tester.tap(find.text(app.texts.tryAgain));
    await app.tester.pump();
  }),
  _screen('home-map-not-shown', (app) async {
    app.server.map = null;
    await app.enter();
  }),
  _screen('home-destination', (app) async {
    app.location.block = null;
    app.knowPlaces();
    await app.enter();
    await app.findHere(accuracyMetres: 1500);
    await app.tap(app.texts.whereTo);
    await app.search(app.texts.destination);
    await app.tap(PlayedRiderApp.isolated(PlayedRiderApp.cafe.name));
    await app.tester.tap(find.byType(BackButton));
    await app.rest();
  }),
  _screen('home-both', (app) => app.chooseBoth()),
  _screen('estimate-awaited', (app) async {
    await app.chooseBoth();
    app.server.hold();
    await app.tester.tap(find.byTooltip(app.texts.clearDestination));
    await app.tester.pumpAndSettle();
    await app.tester.tap(find.text(app.texts.whereTo));
    await app.tester.pumpAndSettle();
    await app.tester.tap(find.text(app.texts.chooseOnMap));
    await app.tester.pumpAndSettle();
    app.map.restOver(PlayedMapApp.endPlace);
    await app.tester.pumpAndSettle();
    await app.tester.tap(find.text(app.texts.takePoint));
    await app.wait();
  }),
  _screen('estimate-selected', (app) async {
    await app.chooseBoth();
    final last = find.text(
      PlayedRiderApp.isolated(
        app.server.trips.types.last.nameIn(app.core.language.value.code),
      ),
    );
    await app.tester.ensureVisible(last);
    await app.tester.pumpAndSettle();
    await app.tester.tap(last);
    await app.tester.pumpAndSettle();
  }),
  _screen('estimate-ended', (app) async {
    await app.chooseBoth();
    await app.tester.pump(const Duration(minutes: 6));
    await app.tester.pumpAndSettle();
  }),
  _screen('estimate-outside', (app) async {
    app.server.trips.isServed = (_) => false;
    await app.chooseBoth();
  }),
  _screen('estimate-no-type', (app) async {
    app.server.trips.types.clear();
    await app.chooseBoth();
  }),
  _screen('estimate-no-route', (app) async {
    app.server.route = null;
    await app.chooseBoth();
  }),
  _screen('estimate-too-near', (app) async {
    app.knowPlaces();
    await app.enter();
    await app.movePinTo(PlayedRiderApp.cafe.place);
    await app.tap(app.texts.whereTo);
    await app.search(app.texts.destination);
    await app.tap(PlayedRiderApp.isolated(PlayedRiderApp.cafe.name));
  }),
  _screen('estimate-limit', (app) async {
    app.server.instead[Operations.estimateFares] = _limit;
    await app.chooseBoth();
  }),
  _screen('estimate-not-available', (app) async {
    app.server.trips.isRouteServiceAway = true;
    await app.chooseBoth();
  }),
  _screen('estimate-offline', (app) async {
    await app.chooseBoth();
    app.server.isOnline = false;
    await app.tester.pump(const Duration(minutes: 6));
    await app.tap(app.texts.newEstimate);
    await app.giveUp();
  }),
  _screen('estimate-new', (app) async {
    await app.chooseBoth();
    app.server.instead[Operations.requestTrip] = (request) =>
        request.refuse(ErrorCodes.estimateExpired);
    await app.tap(app.texts.requestTrip);
  }),
  _screen('request-sending', (app) async {
    await app.chooseBoth();
    app.server.hold();
    await app.tester.tap(find.text(app.texts.requestTrip));
    await app.tester.pump();
    await app.tester.pump(const Duration(milliseconds: 300));
  }),
  _screen('request-offline', (app) async {
    await app.chooseBoth();
    app.server.isOnline = false;
    await app.tap(app.texts.requestTrip);
  }),
  _screen('request-limit', (app) async {
    await app.chooseBoth();
    app.server.instead[Operations.requestTrip] = _limit;
    await app.tap(app.texts.requestTrip);
  }),
  _screen('home-trip', (app) async {
    await app.requestTrip();
    await app.goBack();
  }),
  _screen('home-trip-ended', (app) async {
    final trip = await app.requestTrip();
    await app.goBack();
    app.server.trips.endSearch(trip);
    await app.tester.pumpAndSettle();
  }),
  _screen('trip-search', (app) async {
    await app.requestTrip();
    await app.tester.pump(const Duration(seconds: 65));
    await app.tester.pumpAndSettle();
  }),
  _screen('trip-search-again', (app) async {
    final trip = await app.requestTrip();
    await app.tester.pump(const Duration(seconds: 20));
    app.server.trips
      ..accept(trip)
      ..giveBack(trip);
    await app.tester.pumpAndSettle();
  }),
  _screen('trip-search-offline', (app) async {
    await app.requestTrip();
    app.server.isOnline = false;
    app.phone.channel
      ..isReachable = false
      ..drop();
    await app.tester.pump(const Duration(seconds: 20));
    await app.giveUp();
  }),
  _screen('trip-cancel', (app) async {
    await app.requestTrip();
    await app.openCancellation();
  }),
  _screen('trip-cancel-offline', (app) async {
    await app.requestTrip();
    await app.openCancellation();
    await app.tap(app.texts.riderChangedMind);
    app.server.isOnline = false;
    await app.tester.tap(find.byType(MainButton));
    await app.tester.pumpAndSettle();
  }),
  _screen('trip-cancel-driver', (app) async {
    await app.rideWith();
    await app.openCancellation();
    await app.tap(app.texts.riderDriverLate);
  }),
  _screen('trip-cancel-refused', (app) async {
    await app.rideWith();
    await app.openCancellation();
    await app.tap(app.texts.riderOther);
    await app.tester.enterText(app.field(app.texts.ownReason), 'س' * 201);
    await app.tester.pumpAndSettle();
    await app.press();
  }),
  _screen('trip-cancel-too-late', (app) async {
    final trip = await app.rideTo(TripState.arrived);
    await app.openCancellation();
    await app.tap(app.texts.riderChangedMind);
    app.server.trips.start(trip);
    await app.tester.pumpAndSettle();
  }),
  _screen('trip-no-driver', (app) async {
    app.server.trips.endSearch(await app.requestTrip());
    await app.tester.pumpAndSettle();
  }),
  _screen('trip-accepted', (app) => app.rideWith()),
  _screen(
    'trip-accepted-without-place',
    (app) => app.rideWith(driver: PlayedDriver.second, at: null),
  ),
  _screen('trip-accepted-late', (app) async {
    await app.rideWith();
    app.phone.channel
      ..isReachable = false
      ..drop();
    await app.tester.pump(const Duration(seconds: 6));
    await app.tester.pumpAndSettle();
  }),
  _screen('trip-long-code', (app) async {
    final trip = await app.requestTrip();
    app.server.trips
      ..accept(trip, at: PlayedRiderApp.farAway)
      ..setCode(trip, '48315976');
    await app.tester.pumpAndSettle();
  }),
  _screen('trip-without-code', (app) async {
    final trip = await app.requestTrip();
    app.server.trips
      ..accept(trip, at: PlayedRiderApp.farAway)
      ..loseCode(trip);
    await app.tester.pumpAndSettle();
  }),
  _screen('trip-signal-lost', (app) async {
    final trip = await app.rideWith();
    app.server.trips.driveTo(trip, PlayedRiderApp.nearby);
    await app.tester.pump(const Duration(seconds: 95));
    await app.tester.pumpAndSettle();
  }),
  _screen('trip-arrived', (app) async {
    final trip = await app.rideTo(TripState.arrived);
    app.server.trips.driveTo(trip, PlayedMapApp.startPlace, direction: 140);
    await app.tester.pumpAndSettle();
  }),
  _screen('trip-ride', (app) async {
    final trip = await app.rideTo(TripState.inProgress);
    app.server.trips.driveTo(trip, PlayedRiderApp.onRoad, direction: 105);
    await app.tester.pump(const Duration(seconds: 16));
    await app.tester.pumpAndSettle();
  }),
  _screen('trip-payment', (app) => app.rideTo(TripState.awaitingPayment)),
  _screen(
    'trip-payment-minimum',
    (app) => app.rideTo(TripState.awaitingPayment, fare: smallestFare),
  ),
  _screen('trip-completed', (app) => app.rideTo(TripState.completed)),
  _screen('trip-rating', (app) async {
    await app.rideTo(
      TripState.completed,
      received: const Money(amount: '25000.00', currency: 'SYP'),
    );
    await _fillRating(app);
  }),
  _screen('trip-rating-refused', (app) async {
    await app.rideTo(TripState.completed);
    await app.giveStars(5);
    await app.tester.enterText(app.field(app.texts.comment), 'س' * 501);
    await app.tester.pumpAndSettle();
    await app.press();
  }),
  _screen('trip-rating-offline', (app) async {
    await app.rideTo(TripState.completed);
    await _fillRating(app);
    app.server.isOnline = false;
    await app.press();
  }),
  _screen('trip-rating-closed', (app) async {
    final trip = await app.rideTo(TripState.completed);
    await app.giveStars(3);
    trip.ratingEndsAt = app.server.now;
    await app.press();
  }),
  _screen('trip-rated', (app) async {
    await app.rideTo(TripState.completed);
    await _fillRating(app);
    await app.press();
  }),
  _screen('trip-cancelled', (app) async {
    app.server.trips.cancelByStaff(await app.requestTrip());
    await app.tester.pumpAndSettle();
  }),
  _screen('search', _openSearch),
  _screen('search-loading', (app) async {
    await _openSearch(app);
    app.server.hold();
    await app.tester.enterText(
      app.field(app.texts.destination),
      PlayedRiderApp.query,
    );
    await app.tester.pump(PlaceSearch.pause);
    await app.tester.pump();
  }),
  _screen('search-results', (app) async {
    await _openSearch(app);
    await app.search(app.texts.destination);
  }),
  _screen('search-nothing', (app) async {
    await _openSearch(app);
    app.server.find = PlayedServer.findNothing;
    await app.search(app.texts.destination);
  }),
  _screen('search-not-available', (app) async {
    await _openSearch(app);
    app.server.find = (_) =>
        const PlacesFound(items: [PlayedRiderApp.cafe], complete: false);
    await app.search(app.texts.destination);
  }),
  _screen('search-offline', (app) async {
    await _openSearch(app);
    app.server.isOnline = false;
    await app.search(app.texts.destination);
  }),
  _screen('search-error', (app) async {
    await _openSearch(app);
    app.server.instead[Operations.searchPlaces] = _fail;
    await app.search(app.texts.destination);
  }),
  _screen('pin', (app) async {
    await _openSearch(app);
    await app.tap(app.texts.chooseOnMap);
    await app.movePinTo(PlayedMapApp.endPlace);
  }),
  _screen('pin-without-name', (app) async {
    await _openSearch(app);
    app.server.isOnline = false;
    await app.tap(app.texts.chooseOnMap);
    await app.movePinTo(PlayedMapApp.endPlace);
    await app.giveUp();
  }),
  _screen('addresses-empty', (app) async {
    await app.enter();
    await app.openAddresses();
  }),
  _screen('addresses', _openAddresses),
  _screen('addresses-loading', (app) async {
    await app.enter();
    app.server.hold();
    await app.tester.tap(find.byTooltip(app.texts.savedAddresses));
    for (var i = 0; i < 20; i++) {
      await app.tester.pump(const Duration(milliseconds: 50));
    }
  }),
  _screen('addresses-offline', (app) async {
    await app.enter();
    app.server.isOnline = false;
    await app.openAddresses();
  }),
  _screen('addresses-error', (app) async {
    app.server.instead[Operations.listSavedAddresses] = _fail;
    await app.enter();
    await app.openAddresses();
  }),
  _screen('address-delete', (app) async {
    await _openAddresses(app);
    await app.tester.tap(find.byTooltip(app.texts.deleteAddress).first);
    await app.tester.pumpAndSettle();
  }),
  _screen('address-point', (app) async {
    app.knowPlaces();
    await app.enter();
    await app.openAddresses();
    await app.tap(app.texts.addAddress);
  }),
  _screen('address-new', _openNewAddress),
  _screen('address-change', (app) async {
    await _openAddresses(app);
    await app.tester.tap(find.byTooltip(app.texts.changeAddress).last);
    await app.tester.pumpAndSettle();
  }),
  _screen('address-replace', (app) async {
    app.keepAddress(AddressType.home);
    await _openNewAddress(app);
    await app.tap(app.texts.homeAddress);
    await app.tap(app.texts.saveAddress);
  }),
  _screen('address-limit', (app) async {
    app.server.mostAddresses = 0;
    await _openNewAddress(app);
    await app.tap(app.texts.saveAddress);
  }),
  _screen('address-refused', (app) async {
    await _openNewAddress(app);
    await app.tester.enterText(
      app.field(app.texts.addressDescription),
      'ن' * 101,
    );
    await app.tap(app.texts.saveAddress);
  }),
  _screen('registration-offline', (app) async {
    await app.continueRegistration();
    app.server.isOnline = false;
    await app.start();
  }),
  _screen('registration-error', (app) async {
    app.server.instead[Operations.getRiderConsents] = _fail;
    await app.continueRegistration();
  }),
  _screen('terms', (app) => app.continueRegistration()),
  _screen(
    'privacy-policy',
    (app) => app.continueRegistration(accepted: [DocumentType.terms]),
  ),
  _screen('terms-loading', (app) async {
    app.server.instead[Operations.getDocument] = _fail;
    await app.continueRegistration();
    app.server.hold();
    await app.tester.tap(find.text(app.texts.tryAgain));
    await app.tester.pump();
  }),
  _screen('terms-offline', (app) async {
    app.server.instead[Operations.getDocument] = (request) {
      app.server.isOnline = false;
      return request.refuse(ErrorCodes.temporarilyUnavailable);
    };
    await app.continueRegistration();
    await app.tap(app.texts.tryAgain);
  }),
  _screen('terms-error', (app) async {
    app.server.instead[Operations.getDocument] = _fail;
    await app.continueRegistration();
  }),
  _screen('terms-missing', (app) async {
    app.server.documents.clear();
    await app.continueRegistration();
  }),
  _screen('terms-changed', (app) async {
    await app.continueRegistration();
    app.server.documents[DocumentType.terms] = secondTerms;
    await app.agree();
  }),
  _screen('profile', (app) async {
    await app.enter();
    await app.openProfile();
  }),
  _screen('profile-refused', (app) async {
    await app.enter();
    await app.openProfile();
    await app.typeName('x');
    await app.tap(app.texts.saveName);
  }),
  _screen('profile-loading', (app) async {
    app.server.instead[Operations.getRiderProfile] = _fail;
    await app.enter();
    await app.openProfile();
    app.server.hold();
    await app.tester.tap(find.text(app.texts.tryAgain));
    await app.tester.pump();
  }),
  _screen('profile-error', (app) async {
    app.server.instead[Operations.getRiderProfile] = _fail;
    await app.enter();
    await app.openProfile();
  }),
  _screen('profile-offline', (app) async {
    await app.enter();
    await app.openProfile();
    app.server.isOnline = false;
    await app.typeName('ليلى');
    await app.tap(app.texts.saveName);
  }),
  _screen('deletion', (app) async {
    await app.enter();
    await app.openProfile();
    await app.openDeletion();
  }),
  _screen('deletion-offline', (app) async {
    await app.enter();
    await app.openProfile();
    await app.openDeletion();
    app.server.isOnline = false;
    await app.tap(app.texts.sendCode);
  }),
  _screen('deletion-limit', (app) async {
    app.server.instead[Operations.requestDeletionCode] = _limit;
    await _askForDeletion(app);
  }),
  _screen('deletion-code', _askForDeletion),
  _screen('deletion-code-wrong', (app) async {
    await _askForDeletion(app);
    await app.typeDeletionCode('111111');
  }),
  _screen('deletion-code-ended', (app) async {
    await app.enter();
    await app.openProfile();
    await app.openDeletion();
    app.server.newCodeInSeconds = 165;
    await app.tap(app.texts.sendCode);
    await app.tester.pump(const Duration(seconds: 121));
    await app.tester.pumpAndSettle();
  }),
  _screen('deletion-sending', (app) async {
    await _askForDeletion(app);
    app.server.hold();
    await app.tester.enterText(find.byType(CodeField), PlayedServer.rightCode);
    await app.tester.pump();
    await app.tester.tap(find.text(app.texts.deleteForGood));
    await app.tester.pump();
  }),
  _screen('deletion-open-trip', (app) async {
    app.server.hasOpenTrip = true;
    await _askForDeletion(app);
    await app.typeDeletionCode();
  }),
  _screen('deletion-blocked', (app) async {
    await app.beBlocked();
    await app.openDeletion();
  }),
  _screen('deletion-blocked-code', (app) async {
    await app.beBlocked();
    await app.openDeletion();
    await app.sendNumber();
  }),
  _screen('phone-account-deleted', (app) async {
    await _askForDeletion(app);
    await app.typeDeletionCode();
  }),
];

/// A short ride that costs the minimum. Nothing was rounded.
const smallestFare = FinalFareAnswer(
  total: Money(amount: '15000.00', currency: 'SYP'),
  flagFall: Money(amount: '5000.00', currency: 'SYP'),
  distance: Money(amount: '1850.25', currency: 'SYP'),
  time: Money(amount: '480.00', currency: 'SYP'),
  minimum: Money(amount: '7669.75', currency: 'SYP'),
  rounding: Money(amount: '0.00', currency: 'SYP'),
  distanceMetres: 834,
  durationSeconds: 240,
  distanceMethod: DistanceMethod.matched,
);

/// The version that comes into force while a rider reads the first one.
const secondTerms = PlayedDocument(
  2,
  arabic: 'النص الثاني للشروط.',
  english: 'The second text of the terms.',
  isSample: false,
);

Future<void> _fillRating(PlayedRiderApp app) async {
  final texts = app.texts;
  await app.giveStars(4);
  await app.tapSign(texts.markedGood(texts.safeDriving));
  await app.tapSign(texts.markedBad(texts.cleanVehicle));
  await app.tester.enterText(app.field(texts.comment), 'تعليق للاختبار');
  await app.tester.pumpAndSettle();
}

Future<void> _openSearch(PlayedRiderApp app) async {
  app
    ..knowPlaces()
    ..keepAddress(AddressType.home, description: PlayedRiderApp.description)
    ..keepAddress(AddressType.other);
  await app.enter();
  await app.tap(app.texts.whereTo);
}

Future<void> _openAddresses(PlayedRiderApp app) async {
  app
    ..knowPlaces()
    ..keepAddress(AddressType.other, description: PlayedRiderApp.description)
    ..keepAddress(AddressType.work)
    ..keepAddress(AddressType.home);
  await app.enter();
  await app.openAddresses();
}

/// The form with the point of a result.
Future<void> _openNewAddress(PlayedRiderApp app) async {
  app.knowPlaces();
  await app.enter();
  await app.openAddresses();
  await app.tap(app.texts.addAddress);
  await app.search(app.texts.point);
  await app.tap(PlayedRiderApp.isolated(PlayedRiderApp.cafe.name));
}

PlayedAnswer _fail(PlayedRequest request) =>
    request.refuse('common.unexpected_error');

PlayedAnswer _limit(PlayedRequest request) => request.refuse(
  ErrorCodes.rateLimited,
  retryAfter: const Duration(minutes: 7, seconds: 30),
);

Future<void> _askForDeletion(PlayedRiderApp app) async {
  await app.enter();
  await app.openProfile();
  await app.openDeletion();
  await app.tap(app.texts.sendCode);
}

PlayedScreen _screen(String name, Future<void> Function(PlayedRiderApp) open) =>
    PlayedScreen(name, (app) => open(app as PlayedRiderApp));
