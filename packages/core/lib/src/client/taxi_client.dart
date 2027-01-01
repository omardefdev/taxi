// Written by tools/client.py from api/openapi.v1.json. Never change it by hand:
//   python tools/client.py write

import 'package:taxi_core/src/network/api_operation.dart';
import 'package:taxi_core/src/network/json_reader.dart';

/// Every operation of the interface.
abstract final class Operations {
  static const acceptDocument = ApiOperation(
    'AcceptDocument',
    'POST',
    '/api/v1/rider/consents',
    needsSession: true,
  );
  static const acceptOffer = ApiOperation(
    'AcceptOffer',
    'POST',
    '/api/v1/driver/offers/{id}/accept',
    needsSession: true,
  );
  static const arriveAtPickup = ApiOperation(
    'ArriveAtPickup',
    'POST',
    '/api/v1/trips/{id}/arrive',
    needsSession: true,
  );
  static const cancelTrip = ApiOperation(
    'CancelTrip',
    'POST',
    '/api/v1/trips/{id}/cancel',
    needsSession: true,
  );
  static const changeDriverProfile = ApiOperation(
    'ChangeDriverProfile',
    'PATCH',
    '/api/v1/driver/profile',
    needsSession: true,
  );
  static const changeRiderProfile = ApiOperation(
    'ChangeRiderProfile',
    'PATCH',
    '/api/v1/rider/profile',
    needsSession: true,
  );
  static const changeSavedAddress = ApiOperation(
    'ChangeSavedAddress',
    'PATCH',
    '/api/v1/rider/saved-addresses/{id}',
    needsSession: true,
  );
  static const confirmCashPayment = ApiOperation(
    'ConfirmCashPayment',
    'POST',
    '/api/v1/trips/{id}/cash-payment',
    needsSession: true,
  );
  static const deleteAccount = ApiOperation(
    'DeleteAccount',
    'POST',
    '/api/v1/rider/account/deletion',
    needsSession: true,
  );
  static const deleteAccountOfNumber = ApiOperation(
    'DeleteAccountOfNumber',
    'POST',
    '/api/v1/auth/account-deletion',
    needsSession: false,
  );
  static const deleteSavedAddress = ApiOperation(
    'DeleteSavedAddress',
    'DELETE',
    '/api/v1/rider/saved-addresses/{id}',
    needsSession: true,
  );
  static const endTrip = ApiOperation(
    'EndTrip',
    'POST',
    '/api/v1/trips/{id}/end',
    needsSession: true,
  );
  static const estimateFares = ApiOperation(
    'EstimateFares',
    'POST',
    '/api/v1/catalog/estimates',
    needsSession: true,
  );
  static const findAddress = ApiOperation(
    'FindAddress',
    'GET',
    '/api/v1/maps/reverse',
    needsSession: true,
  );
  static const findRoute = ApiOperation(
    'FindRoute',
    'GET',
    '/api/v1/maps/route',
    needsSession: true,
  );
  static const getAppConfig = ApiOperation(
    'GetAppConfig',
    'GET',
    '/api/v1/public/app-config',
    needsSession: false,
  );
  static const getCurrentOffer = ApiOperation(
    'GetCurrentOffer',
    'GET',
    '/api/v1/driver/offers/current',
    needsSession: true,
  );
  static const getDocument = ApiOperation(
    'GetDocument',
    'GET',
    '/api/v1/public/documents/{type}',
    needsSession: false,
  );
  static const getDriverProfile = ApiOperation(
    'GetDriverProfile',
    'GET',
    '/api/v1/driver/profile',
    needsSession: true,
  );
  static const getDriverState = ApiOperation(
    'GetDriverState',
    'GET',
    '/api/v1/driver/state',
    needsSession: true,
  );
  static const getInvoice = ApiOperation(
    'GetInvoice',
    'GET',
    '/api/v1/trips/{id}/invoice',
    needsSession: true,
  );
  static const getRiderConsents = ApiOperation(
    'GetRiderConsents',
    'GET',
    '/api/v1/rider/consents',
    needsSession: true,
  );
  static const getRiderProfile = ApiOperation(
    'GetRiderProfile',
    'GET',
    '/api/v1/rider/profile',
    needsSession: true,
  );
  static const getTrip = ApiOperation(
    'GetTrip',
    'GET',
    '/api/v1/trips/{id}',
    needsSession: true,
  );
  static const goOffline = ApiOperation(
    'GoOffline',
    'POST',
    '/api/v1/driver/offline',
    needsSession: true,
  );
  static const goOnline = ApiOperation(
    'GoOnline',
    'POST',
    '/api/v1/driver/online',
    needsSession: true,
  );
  static const listCurrentTrips = ApiOperation(
    'ListCurrentTrips',
    'GET',
    '/api/v1/trips/current',
    needsSession: true,
  );
  static const listDriverNotifications = ApiOperation(
    'ListDriverNotifications',
    'GET',
    '/api/v1/driver/notifications',
    needsSession: true,
  );
  static const listRiderNotifications = ApiOperation(
    'ListRiderNotifications',
    'GET',
    '/api/v1/rider/notifications',
    needsSession: true,
  );
  static const listSavedAddresses = ApiOperation(
    'ListSavedAddresses',
    'GET',
    '/api/v1/rider/saved-addresses',
    needsSession: true,
  );
  static const listTrips = ApiOperation(
    'ListTrips',
    'GET',
    '/api/v1/trips',
    needsSession: true,
  );
  static const rateTrip = ApiOperation(
    'RateTrip',
    'POST',
    '/api/v1/trips/{id}/rating',
    needsSession: true,
  );
  static const readDriverNotifications = ApiOperation(
    'ReadDriverNotifications',
    'POST',
    '/api/v1/driver/notifications/read',
    needsSession: true,
  );
  static const readRiderNotifications = ApiOperation(
    'ReadRiderNotifications',
    'POST',
    '/api/v1/rider/notifications/read',
    needsSession: true,
  );
  static const refreshTokens = ApiOperation(
    'RefreshTokens',
    'POST',
    '/api/v1/auth/token/refresh',
    needsSession: false,
  );
  static const registerRider = ApiOperation(
    'RegisterRider',
    'POST',
    '/api/v1/rider/registration',
    needsSession: true,
  );
  static const rejectOffer = ApiOperation(
    'RejectOffer',
    'POST',
    '/api/v1/driver/offers/{id}/reject',
    needsSession: true,
  );
  static const removePushToken = ApiOperation(
    'RemovePushToken',
    'DELETE',
    '/api/v1/devices/current/push-token',
    needsSession: true,
  );
  static const reportNoShow = ApiOperation(
    'ReportNoShow',
    'POST',
    '/api/v1/trips/{id}/no-show',
    needsSession: true,
  );
  static const requestCode = ApiOperation(
    'RequestCode',
    'POST',
    '/api/v1/auth/otp/request',
    needsSession: false,
  );
  static const requestDeletionCode = ApiOperation(
    'RequestDeletionCode',
    'POST',
    '/api/v1/rider/account/deletion/code',
    needsSession: true,
  );
  static const requestDeletionCodeOfNumber = ApiOperation(
    'RequestDeletionCodeOfNumber',
    'POST',
    '/api/v1/auth/account-deletion/code',
    needsSession: false,
  );
  static const requestTrip = ApiOperation(
    'RequestTrip',
    'POST',
    '/api/v1/trips',
    needsSession: true,
  );
  static const saveAddress = ApiOperation(
    'SaveAddress',
    'POST',
    '/api/v1/rider/saved-addresses',
    needsSession: true,
  );
  static const searchPlaces = ApiOperation(
    'SearchPlaces',
    'GET',
    '/api/v1/maps/search',
    needsSession: true,
  );
  static const sendLocations = ApiOperation(
    'SendLocations',
    'POST',
    '/api/v1/driver/locations',
    needsSession: true,
  );
  static const signOut = ApiOperation(
    'SignOut',
    'POST',
    '/api/v1/auth/sign-out',
    needsSession: true,
  );
  static const startTrip = ApiOperation(
    'StartTrip',
    'POST',
    '/api/v1/trips/{id}/start',
    needsSession: true,
  );
  static const storePushToken = ApiOperation(
    'StorePushToken',
    'PUT',
    '/api/v1/devices/current/push-token',
    needsSession: true,
  );
  static const verifyCode = ApiOperation(
    'VerifyCode',
    'POST',
    '/api/v1/auth/otp/verify',
    needsSession: false,
  );
  static const all = [
    acceptDocument,
    acceptOffer,
    arriveAtPickup,
    cancelTrip,
    changeDriverProfile,
    changeRiderProfile,
    changeSavedAddress,
    confirmCashPayment,
    deleteAccount,
    deleteAccountOfNumber,
    deleteSavedAddress,
    endTrip,
    estimateFares,
    findAddress,
    findRoute,
    getAppConfig,
    getCurrentOffer,
    getDocument,
    getDriverProfile,
    getDriverState,
    getInvoice,
    getRiderConsents,
    getRiderProfile,
    getTrip,
    goOffline,
    goOnline,
    listCurrentTrips,
    listDriverNotifications,
    listRiderNotifications,
    listSavedAddresses,
    listTrips,
    rateTrip,
    readDriverNotifications,
    readRiderNotifications,
    refreshTokens,
    registerRider,
    rejectOffer,
    removePushToken,
    reportNoShow,
    requestCode,
    requestDeletionCode,
    requestDeletionCodeOfNumber,
    requestTrip,
    saveAddress,
    searchPlaces,
    sendLocations,
    signOut,
    startTrip,
    storePushToken,
    verifyCode,
  ];
}

/// The interface of the server, with one method per operation. Every failure is an `ApiFailure`.
final class TaxiClient {
  const TaxiClient(this._sender);
  final ApiSender _sender;

  /// Accepts the version of a document that the app showed. The last missing acceptance finishes the registration of a rider with a name.
  Future<RiderConsents> acceptDocument(AcceptDocumentBody body) => _sender.send(
    Operations.acceptDocument,
    RiderConsents.fromJson,
    body: body.toJson(),
  );

  /// The driver takes the trip. The first acceptance of a trip wins.
  Future<AcceptedOfferAnswer> acceptOffer({
    required String id,
    required String idempotencyKey,
  }) => _sender.send(
    Operations.acceptOffer,
    AcceptedOfferAnswer.fromJson,
    path: {'id': id},
    headers: {'Idempotency-Key': idempotencyKey},
  );

  /// The driver is at the pickup point. The place that his app sent last decides.
  Future<TripAnswer> arriveAtPickup({required String id}) => _sender.send(
    Operations.arriveAtPickup,
    TripAnswer.fromJson,
    path: {'id': id},
  );

  /// A rider cancels a trip that has not started. A driver gives it back, and it looks for another driver.
  Future<void> cancelTrip(CancelTripBody body, {required String id}) =>
      _sender.send(
        Operations.cancelTrip,
        readNothing,
        path: {'id': id},
        body: body.toJson(),
      );

  /// Changes the language.
  Future<DriverProfile> changeDriverProfile(ChangeDriverProfileBody body) =>
      _sender.send(
        Operations.changeDriverProfile,
        DriverProfile.fromJson,
        body: body.toJson(),
      );

  /// Changes the name or the language. The name needs a finished registration.
  Future<RiderProfile> changeRiderProfile(ChangeRiderProfileBody body) =>
      _sender.send(
        Operations.changeRiderProfile,
        RiderProfile.fromJson,
        body: body.toJson(),
      );

  /// Changes the type, the place or the description of a saved address, or more than one of them.
  Future<SavedAddressAnswer> changeSavedAddress(
    ChangeSavedAddressBody body, {
    required String id,
  }) => _sender.send(
    Operations.changeSavedAddress,
    SavedAddressAnswer.fromJson,
    path: {'id': id},
    body: body.toJson(),
  );

  /// Confirms the cash that the driver received, and completes the trip.
  Future<TripAnswer> confirmCashPayment(
    ConfirmCashBody body, {
    required String id,
    required String idempotencyKey,
  }) => _sender.send(
    Operations.confirmCashPayment,
    TripAnswer.fromJson,
    path: {'id': id},
    headers: {'Idempotency-Key': idempotencyKey},
    body: body.toJson(),
  );

  /// Deletes the own account for good. The name and the number go, and the trips and the invoices stay without them.
  Future<void> deleteAccount(DeleteAccountBody body) =>
      _sender.send(Operations.deleteAccount, readNothing, body: body.toJson());

  /// Deletes the rider account of a number for good, also one that staff blocked.
  Future<void> deleteAccountOfNumber(DeleteAccountOfNumberBody body) => _sender
      .send(Operations.deleteAccountOfNumber, readNothing, body: body.toJson());

  /// Deletes a saved address. One that is gone answers `common.not_found`.
  Future<void> deleteSavedAddress({required String id}) => _sender.send(
    Operations.deleteSavedAddress,
    readNothing,
    path: {'id': id},
  );

  /// Ends the ride. The answer has the final fare.
  Future<TripAnswer> endTrip({required String id, EndTripBody? body}) =>
      _sender.send(
        Operations.endTrip,
        TripAnswer.fromJson,
        path: {'id': id},
        body: body?.toJson(),
      );

  /// Estimates the fare of a trip for each service type that is offered at the pickup point.
  Future<FareEstimates> estimateFares(EstimateFaresBody body) => _sender.send(
    Operations.estimateFares,
    FareEstimates.fromJson,
    body: body.toJson(),
  );

  /// Names a point. A point far from everything known has no name, and that is no error.
  Future<AddressFound> findAddress({
    required double lat,
    required double lng,
  }) => _sender.send(
    Operations.findAddress,
    AddressFound.fromJson,
    query: {'lat': lat, 'lng': lng},
  );

  /// The route by car from one place to another.
  Future<RouteFound> findRoute({
    required double fromLat,
    required double fromLng,
    required double toLat,
    required double toLng,
  }) => _sender.send(
    Operations.findRoute,
    RouteFound.fromJson,
    query: {
      'fromLat': fromLat,
      'fromLng': fromLng,
      'toLat': toLat,
      'toLng': toLng,
    },
  );

  /// The settings, the feature flags and the minimum version for the app that asks. An old app is never refused here.
  Future<AppConfig> getAppConfig() =>
      _sender.send(Operations.getAppConfig, AppConfig.fromJson);

  /// The open offer of the driver with what he needs to decide. None is an answer too.
  Future<CurrentOfferAnswer> getCurrentOffer() =>
      _sender.send(Operations.getCurrentOffer, CurrentOfferAnswer.fromJson);

  /// The version in force of the terms of use (terms) or of the privacy policy (privacy-policy), in the language of the request.
  Future<DocumentInForce> getDocument({required String type}) => _sender.send(
    Operations.getDocument,
    DocumentInForce.fromJson,
    path: {'type': type},
  );

  /// The name and the language of the own account.
  Future<DriverProfile> getDriverProfile() =>
      _sender.send(Operations.getDriverProfile, DriverProfile.fromJson);

  /// Whether the driver is online, is present, and holds a trip.
  Future<DriverStateAnswer> getDriverState() =>
      _sender.send(Operations.getDriverState, DriverStateAnswer.fromJson);

  /// The invoice of a completed trip. A trip in another state has none.
  Future<InvoiceAnswer> getInvoice({required String id}) => _sender.send(
    Operations.getInvoice,
    InvoiceAnswer.fromJson,
    path: {'id': id},
  );

  /// For each document the version in force, and whether this rider accepted it.
  Future<RiderConsents> getRiderConsents() =>
      _sender.send(Operations.getRiderConsents, RiderConsents.fromJson);

  /// The name, the language and the state of the own account.
  Future<RiderProfile> getRiderProfile() =>
      _sender.send(Operations.getRiderProfile, RiderProfile.fromJson);

  /// One trip of the rider or of the driver.
  Future<TripAnswer> getTrip({required String id}) =>
      _sender.send(Operations.getTrip, TripAnswer.fromJson, path: {'id': id});

  /// The driver wants no offers. Who holds a trip goes offline when the trip leaves him.
  Future<DriverStateAnswer> goOffline() =>
      _sender.send(Operations.goOffline, DriverStateAnswer.fromJson);

  /// The driver wants offers from now on. It takes back an offline that waits for the end of a trip.
  Future<DriverStateAnswer> goOnline() =>
      _sender.send(Operations.goOnline, DriverStateAnswer.fromJson);

  /// The open trips of the rider, or the trip that the driver holds. None is an answer too.
  Future<CurrentTripsAnswer> listCurrentTrips() =>
      _sender.send(Operations.listCurrentTrips, CurrentTripsAnswer.fromJson);

  /// The notifications of the driver, the newest first. What is read here counts as received, so it gets no push any more.
  Future<NotificationListAnswer> listDriverNotifications({
    int? limit,
    String? cursor,
  }) => _sender.send(
    Operations.listDriverNotifications,
    NotificationListAnswer.fromJson,
    query: {'limit': ?limit, 'cursor': ?cursor},
  );

  /// The notifications of the rider, the newest first. What is read here counts as received, so it gets no push any more.
  Future<NotificationListAnswer> listRiderNotifications({
    int? limit,
    String? cursor,
  }) => _sender.send(
    Operations.listRiderNotifications,
    NotificationListAnswer.fromJson,
    query: {'limit': ?limit, 'cursor': ?cursor},
  );

  /// The saved addresses of the caller: the home, the work, then the others, the newest first. All of them at once.
  Future<SavedAddressesAnswer> listSavedAddresses() => _sender.send(
    Operations.listSavedAddresses,
    SavedAddressesAnswer.fromJson,
  );

  /// The past trips of the caller, the newest request first. An open trip is not among them.
  Future<TripHistoryAnswer> listTrips({int? limit, String? cursor}) =>
      _sender.send(
        Operations.listTrips,
        TripHistoryAnswer.fromJson,
        query: {'limit': ?limit, 'cursor': ?cursor},
      );

  /// Rates a completed trip, once and only for some time. Nobody can change the rating.
  Future<TripAnswer> rateTrip(RateTripBody body, {required String id}) =>
      _sender.send(
        Operations.rateTrip,
        TripAnswer.fromJson,
        path: {'id': id},
        body: body.toJson(),
      );

  /// The driver has read every notification up to this one.
  Future<UnreadAnswer> readDriverNotifications(ReadNotificationsBody body) =>
      _sender.send(
        Operations.readDriverNotifications,
        UnreadAnswer.fromJson,
        body: body.toJson(),
      );

  /// The rider has read every notification up to this one.
  Future<UnreadAnswer> readRiderNotifications(ReadNotificationsBody body) =>
      _sender.send(
        Operations.readRiderNotifications,
        UnreadAnswer.fromJson,
        body: body.toJson(),
      );

  /// Replaces both tokens. An old refresh token ends the session, except a repetition within 60 seconds.
  Future<SessionTokens> refreshTokens(RefreshTokensBody body) => _sender.send(
    Operations.refreshTokens,
    SessionTokens.fromJson,
    body: body.toJson(),
  );

  /// Gives a new rider a name. The account becomes Active when both documents are accepted too. For an active rider it changes nothing.
  Future<RiderProfile> registerRider(RegisterRiderBody body) => _sender.send(
    Operations.registerRider,
    RiderProfile.fromJson,
    body: body.toJson(),
  );

  /// The driver says no, without a reason. He never gets this trip from a search again.
  Future<void> rejectOffer({required String id}) =>
      _sender.send(Operations.rejectOffer, readNothing, path: {'id': id});

  /// This device gets no push any more. A second time changes nothing.
  Future<void> removePushToken() =>
      _sender.send(Operations.removePushToken, readNothing);

  /// The rider does not come to the pickup point. The state stays, and staff call the rider.
  Future<TripAnswer> reportNoShow({required String id}) => _sender.send(
    Operations.reportNoShow,
    TripAnswer.fromJson,
    path: {'id': id},
  );

  /// Sends a verification code by SMS. The rider app speaks of riders, and the driver app of drivers.
  Future<CodeSent> requestCode(RequestCodeBody body) => _sender.send(
    Operations.requestCode,
    CodeSent.fromJson,
    body: body.toJson(),
  );

  /// Sends a deletion code by SMS to the number of the own account.
  Future<CodeSent> requestDeletionCode() =>
      _sender.send(Operations.requestDeletionCode, CodeSent.fromJson);

  /// Sends a deletion code by SMS, for a rider without a session. The answer does not say whether a rider has the number.
  Future<CodeSent> requestDeletionCodeOfNumber(RequestDeletionCodeBody body) =>
      _sender.send(
        Operations.requestDeletionCodeOfNumber,
        CodeSent.fromJson,
        body: body.toJson(),
      );

  /// Requests a trip with an estimate. The trip looks for a driver at once.
  Future<TripAnswer> requestTrip(
    RequestTripBody body, {
    required String idempotencyKey,
  }) => _sender.send(
    Operations.requestTrip,
    TripAnswer.fromJson,
    headers: {'Idempotency-Key': idempotencyKey},
    body: body.toJson(),
  );

  /// Keeps an address. An identifier that the caller has already changes nothing, and answers with the address as it stands.
  Future<SavedAddressAnswer> saveAddress(SaveAddressBody body) => _sender.send(
    Operations.saveAddress,
    SavedAddressAnswer.fromJson,
    body: body.toJson(),
  );

  /// Finds places by a part of their name. The answer still has the places of the company when the search on the map is down.
  Future<PlacesFound> searchPlaces({
    required String q,
    double? lat,
    double? lng,
  }) => _sender.send(
    Operations.searchPlaces,
    PlacesFound.fromJson,
    query: {'q': q, 'lat': ?lat, 'lng': ?lng},
  );

  /// Takes the locations that the phone of the driver measured. A point with a time that is known already is not stored again, so the same batch may be sent twice. A point that the server does not trust is stored and counted, and no batch is refused for one.
  Future<LocationsReceived> sendLocations(LocationBatchBody body) =>
      _sender.send(
        Operations.sendLocations,
        LocationsReceived.fromJson,
        body: body.toJson(),
      );

  /// Ends this session. The other devices stay signed in.
  Future<void> signOut() => _sender.send(Operations.signOut, readNothing);

  /// Starts the ride with the code of the rider.
  Future<TripAnswer> startTrip(StartTripBody body, {required String id}) =>
      _sender.send(
        Operations.startTrip,
        TripAnswer.fromJson,
        path: {'id': id},
        body: body.toJson(),
      );

  /// The app brings its push token, after a sign-in and at each start. It belongs to this device alone, and goes with the session.
  Future<void> storePushToken(PushTokenBody body) =>
      _sender.send(Operations.storePushToken, readNothing, body: body.toJson());

  /// Opens a session on this device with the code of the SMS. A new number in the rider app gets an account.
  Future<SignedIn> verifyCode(VerifyCodeBody body) => _sender.send(
    Operations.verifyCode,
    SignedIn.fromJson,
    body: body.toJson(),
  );
}

final class AcceptDocumentBody {
  const AcceptDocumentBody({required this.type, required this.number});

  factory AcceptDocumentBody.fromJson(
    Object? json, [
    String place = 'AcceptDocumentBody',
  ]) {
    final object = JsonObject(json, place);
    return AcceptDocumentBody(
      type: object.required('type', DocumentType.fromJson),
      number: object.required('number', readInteger),
    );
  }

  final DocumentType type;
  final int number;

  Map<String, Object?> toJson() => {'type': type.toJson(), 'number': number};
}

final class AcceptedOfferAnswer {
  const AcceptedOfferAnswer({required this.tripId});

  factory AcceptedOfferAnswer.fromJson(
    Object? json, [
    String place = 'AcceptedOfferAnswer',
  ]) {
    final object = JsonObject(json, place);
    return AcceptedOfferAnswer(tripId: object.required('tripId', readText));
  }

  final String tripId;

  Map<String, Object?> toJson() => {'tripId': tripId};
}

enum AccountState {
  registering('Registering'),
  active('Active'),

  /// A value that this version of the app does not know. It is never sent.
  unknown('');

  const AccountState(this.value);
  factory AccountState.fromJson(Object? json, [String place = 'AccountState']) {
    final value = readText(json, place);
    return values.firstWhere(
      (known) => known.value == value,
      orElse: () => unknown,
    );
  }

  /// As it stands in JSON.
  final String value;

  String toJson() => this == unknown
      ? throw StateError('An unknown AccountState is never sent.')
      : value;
}

final class AddressFound {
  const AddressFound({this.name, this.description, required this.complete});

  factory AddressFound.fromJson(Object? json, [String place = 'AddressFound']) {
    final object = JsonObject(json, place);
    return AddressFound(
      name: object.optional('name', readText),
      description: object.optional('description', readText),
      complete: object.required('complete', readFlag),
    );
  }

  final String? name;
  final String? description;
  final bool complete;

  Map<String, Object?> toJson() => {
    'name': ?name,
    'description': ?description,
    'complete': complete,
  };
}

enum AddressType {
  home('Home'),
  work('Work'),
  other('Other'),

  /// A value that this version of the app does not know. It is never sent.
  unknown('');

  const AddressType(this.value);
  factory AddressType.fromJson(Object? json, [String place = 'AddressType']) {
    final value = readText(json, place);
    return values.firstWhere(
      (known) => known.value == value,
      orElse: () => unknown,
    );
  }

  /// As it stands in JSON.
  final String value;

  String toJson() => this == unknown
      ? throw StateError('An unknown AddressType is never sent.')
      : value;
}

final class AppConfig {
  const AppConfig({
    required this.minimumVersion,
    required this.updateRequired,
    this.downloadUrl,
    required this.settings,
    required this.flags,
    this.map,
  });

  factory AppConfig.fromJson(Object? json, [String place = 'AppConfig']) {
    final object = JsonObject(json, place);
    return AppConfig(
      minimumVersion: object.required('minimumVersion', readText),
      updateRequired: object.required('updateRequired', readFlag),
      downloadUrl: object.optional('downloadUrl', readText),
      settings: object.required('settings', readMap(readText)),
      flags: object.required('flags', readMap(readFlag)),
      map: object.optional('map', AppMap.fromJson),
    );
  }

  final String minimumVersion;
  final bool updateRequired;
  final String? downloadUrl;
  final Map<String, String> settings;
  final Map<String, bool> flags;
  final AppMap? map;

  Map<String, Object?> toJson() => {
    'minimumVersion': minimumVersion,
    'updateRequired': updateRequired,
    'downloadUrl': ?downloadUrl,
    'settings': settings,
    'flags': flags,
    'map': ?map?.toJson(),
  };
}

final class AppMap {
  const AppMap({
    required this.address,
    required this.firstPlace,
    required this.firstZoom,
  });

  factory AppMap.fromJson(Object? json, [String place = 'AppMap']) {
    final object = JsonObject(json, place);
    return AppMap(
      address: object.required('address', readText),
      firstPlace: object.required('firstPlace', GeoPoint.fromJson),
      firstZoom: object.required('firstZoom', readNumber),
    );
  }

  final String address;
  final GeoPoint firstPlace;
  final double firstZoom;

  Map<String, Object?> toJson() => {
    'address': address,
    'firstPlace': firstPlace.toJson(),
    'firstZoom': firstZoom,
  };
}

final class CancelTripBody {
  const CancelTripBody({required this.reason, this.text});

  factory CancelTripBody.fromJson(
    Object? json, [
    String place = 'CancelTripBody',
  ]) {
    final object = JsonObject(json, place);
    return CancelTripBody(
      reason: object.required('reason', CancellationReason.fromJson),
      text: object.optional('text', readText),
    );
  }

  final CancellationReason reason;
  final String? text;

  Map<String, Object?> toJson() => {'reason': reason.toJson(), 'text': ?text};
}

final class CancellationAnswer {
  const CancellationAnswer({required this.cancelledBy, required this.reason});

  factory CancellationAnswer.fromJson(
    Object? json, [
    String place = 'CancellationAnswer',
  ]) {
    final object = JsonObject(json, place);
    return CancellationAnswer(
      cancelledBy: object.required('cancelledBy', TripActorKind.fromJson),
      reason: object.required('reason', CancellationReason.fromJson),
    );
  }

  final TripActorKind cancelledBy;
  final CancellationReason reason;

  Map<String, Object?> toJson() => {
    'cancelledBy': cancelledBy.toJson(),
    'reason': reason.toJson(),
  };
}

enum CancellationReason {
  riderChangedMind('rider_changed_mind'),
  riderDriverLate('rider_driver_late'),
  riderWrongAddress('rider_wrong_address'),
  riderDriverAsked('rider_driver_asked'),
  riderOther('rider_other'),
  driverVehicleProblem('driver_vehicle_problem'),
  driverCannotReach('driver_cannot_reach'),
  driverEmergency('driver_emergency'),
  driverOther('driver_other'),
  adminRiderNoShow('admin_rider_no_show'),
  adminRiderRequest('admin_rider_request'),
  adminSafety('admin_safety'),
  adminDuplicate('admin_duplicate'),
  adminOther('admin_other'),

  /// A value that this version of the app does not know. It is never sent.
  unknown('');

  const CancellationReason(this.value);
  factory CancellationReason.fromJson(
    Object? json, [
    String place = 'CancellationReason',
  ]) {
    final value = readText(json, place);
    return values.firstWhere(
      (known) => known.value == value,
      orElse: () => unknown,
    );
  }

  /// As it stands in JSON.
  final String value;

  String toJson() => this == unknown
      ? throw StateError('An unknown CancellationReason is never sent.')
      : value;
}

final class ChangeDriverProfileBody {
  const ChangeDriverProfileBody({this.language});

  factory ChangeDriverProfileBody.fromJson(
    Object? json, [
    String place = 'ChangeDriverProfileBody',
  ]) {
    final object = JsonObject(json, place);
    return ChangeDriverProfileBody(
      language: object.optional('language', Language.fromJson),
    );
  }

  final Language? language;

  Map<String, Object?> toJson() => {'language': ?language?.toJson()};
}

final class ChangeRiderProfileBody {
  const ChangeRiderProfileBody({this.name, this.language});

  factory ChangeRiderProfileBody.fromJson(
    Object? json, [
    String place = 'ChangeRiderProfileBody',
  ]) {
    final object = JsonObject(json, place);
    return ChangeRiderProfileBody(
      name: object.optional('name', readText),
      language: object.optional('language', Language.fromJson),
    );
  }

  final String? name;
  final Language? language;

  Map<String, Object?> toJson() => {
    'name': ?name,
    'language': ?language?.toJson(),
  };
}

final class ChangeSavedAddressBody {
  const ChangeSavedAddressBody({this.type, this.place, this.description});

  factory ChangeSavedAddressBody.fromJson(
    Object? json, [
    String place = 'ChangeSavedAddressBody',
  ]) {
    final object = JsonObject(json, place);
    return ChangeSavedAddressBody(
      type: object.optional('type', AddressType.fromJson),
      place: object.optional('place', GeoPoint.fromJson),
      description: object.optional('description', readText),
    );
  }

  final AddressType? type;
  final GeoPoint? place;
  final String? description;

  Map<String, Object?> toJson() => {
    'type': ?type?.toJson(),
    'place': ?place?.toJson(),
    'description': ?description,
  };
}

final class CodeEntryAnswer {
  const CodeEntryAnswer({required this.length, required this.attemptsLeft});

  factory CodeEntryAnswer.fromJson(
    Object? json, [
    String place = 'CodeEntryAnswer',
  ]) {
    final object = JsonObject(json, place);
    return CodeEntryAnswer(
      length: object.required('length', readInteger),
      attemptsLeft: object.required('attemptsLeft', readInteger),
    );
  }

  final int length;
  final int attemptsLeft;

  Map<String, Object?> toJson() => {
    'length': length,
    'attemptsLeft': attemptsLeft,
  };
}

final class CodeSent {
  const CodeSent({
    required this.codeEndsInSeconds,
    required this.newCodeInSeconds,
  });

  factory CodeSent.fromJson(Object? json, [String place = 'CodeSent']) {
    final object = JsonObject(json, place);
    return CodeSent(
      codeEndsInSeconds: object.required('codeEndsInSeconds', readInteger),
      newCodeInSeconds: object.required('newCodeInSeconds', readInteger),
    );
  }

  final int codeEndsInSeconds;
  final int newCodeInSeconds;

  Map<String, Object?> toJson() => {
    'codeEndsInSeconds': codeEndsInSeconds,
    'newCodeInSeconds': newCodeInSeconds,
  };
}

final class CollectedCashAnswer {
  const CollectedCashAnswer({
    required this.received,
    required this.uncollected,
  });

  factory CollectedCashAnswer.fromJson(
    Object? json, [
    String place = 'CollectedCashAnswer',
  ]) {
    final object = JsonObject(json, place);
    return CollectedCashAnswer(
      received: object.required('received', Money.fromJson),
      uncollected: object.required('uncollected', Money.fromJson),
    );
  }

  final Money received;
  final Money uncollected;

  Map<String, Object?> toJson() => {
    'received': received.toJson(),
    'uncollected': uncollected.toJson(),
  };
}

final class ConfirmCashBody {
  const ConfirmCashBody({required this.received, this.lowerAmountReason});

  factory ConfirmCashBody.fromJson(
    Object? json, [
    String place = 'ConfirmCashBody',
  ]) {
    final object = JsonObject(json, place);
    return ConfirmCashBody(
      received: object.required('received', Money.fromJson),
      lowerAmountReason: object.optional('lowerAmountReason', readText),
    );
  }

  final Money received;
  final String? lowerAmountReason;

  Map<String, Object?> toJson() => {
    'received': received.toJson(),
    'lowerAmountReason': ?lowerAmountReason,
  };
}

final class CriterionMark {
  const CriterionMark({required this.criterion, required this.isGood});

  factory CriterionMark.fromJson(
    Object? json, [
    String place = 'CriterionMark',
  ]) {
    final object = JsonObject(json, place);
    return CriterionMark(
      criterion: object.required('criterion', RatingCriterion.fromJson),
      isGood: object.required('isGood', readFlag),
    );
  }

  final RatingCriterion criterion;
  final bool isGood;

  Map<String, Object?> toJson() => {
    'criterion': criterion.toJson(),
    'isGood': isGood,
  };
}

final class CurrentOfferAnswer {
  const CurrentOfferAnswer({required this.offer});

  factory CurrentOfferAnswer.fromJson(
    Object? json, [
    String place = 'CurrentOfferAnswer',
  ]) {
    final object = JsonObject(json, place);
    return CurrentOfferAnswer(
      offer: object.nullable('offer', OfferAnswer.fromJson),
    );
  }

  final OfferAnswer? offer;

  Map<String, Object?> toJson() => {'offer': offer?.toJson()};
}

final class CurrentTripsAnswer {
  const CurrentTripsAnswer({required this.items});

  factory CurrentTripsAnswer.fromJson(
    Object? json, [
    String place = 'CurrentTripsAnswer',
  ]) {
    final object = JsonObject(json, place);
    return CurrentTripsAnswer(
      items: object.required('items', readList(TripAnswer.fromJson)),
    );
  }

  final List<TripAnswer> items;

  Map<String, Object?> toJson() => {
    'items': [for (final value in items) value.toJson()],
  };
}

final class DeleteAccountBody {
  const DeleteAccountBody({required this.code});

  factory DeleteAccountBody.fromJson(
    Object? json, [
    String place = 'DeleteAccountBody',
  ]) {
    final object = JsonObject(json, place);
    return DeleteAccountBody(code: object.required('code', readText));
  }

  final String code;

  Map<String, Object?> toJson() => {'code': code};
}

final class DeleteAccountOfNumberBody {
  const DeleteAccountOfNumberBody({required this.phone, required this.code});

  factory DeleteAccountOfNumberBody.fromJson(
    Object? json, [
    String place = 'DeleteAccountOfNumberBody',
  ]) {
    final object = JsonObject(json, place);
    return DeleteAccountOfNumberBody(
      phone: object.required('phone', readText),
      code: object.required('code', readText),
    );
  }

  final String phone;
  final String code;

  Map<String, Object?> toJson() => {'phone': phone, 'code': code};
}

enum DistanceMethod {
  planned('Planned'),
  matched('Matched'),
  cleanedPoints('CleanedPoints'),

  /// A value that this version of the app does not know. It is never sent.
  unknown('');

  const DistanceMethod(this.value);
  factory DistanceMethod.fromJson(
    Object? json, [
    String place = 'DistanceMethod',
  ]) {
    final value = readText(json, place);
    return values.firstWhere(
      (known) => known.value == value,
      orElse: () => unknown,
    );
  }

  /// As it stands in JSON.
  final String value;

  String toJson() => this == unknown
      ? throw StateError('An unknown DistanceMethod is never sent.')
      : value;
}

final class DocumentConsent {
  const DocumentConsent({
    required this.type,
    required this.numberInForce,
    required this.isAccepted,
  });

  factory DocumentConsent.fromJson(
    Object? json, [
    String place = 'DocumentConsent',
  ]) {
    final object = JsonObject(json, place);
    return DocumentConsent(
      type: object.required('type', DocumentType.fromJson),
      numberInForce: object.nullable('numberInForce', readInteger),
      isAccepted: object.required('isAccepted', readFlag),
    );
  }

  final DocumentType type;
  final int? numberInForce;
  final bool isAccepted;

  Map<String, Object?> toJson() => {
    'type': type.toJson(),
    'numberInForce': numberInForce,
    'isAccepted': isAccepted,
  };
}

final class DocumentInForce {
  const DocumentInForce({
    required this.type,
    required this.number,
    required this.inForceFrom,
    required this.isSample,
    required this.text,
  });

  factory DocumentInForce.fromJson(
    Object? json, [
    String place = 'DocumentInForce',
  ]) {
    final object = JsonObject(json, place);
    return DocumentInForce(
      type: object.required('type', DocumentType.fromJson),
      number: object.required('number', readInteger),
      inForceFrom: object.required('inForceFrom', readTime),
      isSample: object.required('isSample', readFlag),
      text: object.required('text', readText),
    );
  }

  final DocumentType type;
  final int number;
  final DateTime inForceFrom;
  final bool isSample;
  final String text;

  Map<String, Object?> toJson() => {
    'type': type.toJson(),
    'number': number,
    'inForceFrom': inForceFrom.toUtc().toIso8601String(),
    'isSample': isSample,
    'text': text,
  };
}

enum DocumentType {
  terms('Terms'),
  privacyPolicy('PrivacyPolicy'),

  /// A value that this version of the app does not know. It is never sent.
  unknown('');

  const DocumentType(this.value);
  factory DocumentType.fromJson(Object? json, [String place = 'DocumentType']) {
    final value = readText(json, place);
    return values.firstWhere(
      (known) => known.value == value,
      orElse: () => unknown,
    );
  }

  /// As it stands in JSON.
  final String value;

  String toJson() => this == unknown
      ? throw StateError('An unknown DocumentType is never sent.')
      : value;
}

final class DriverPlaceAnswer {
  const DriverPlaceAnswer({required this.place, required this.at});

  factory DriverPlaceAnswer.fromJson(
    Object? json, [
    String place = 'DriverPlaceAnswer',
  ]) {
    final object = JsonObject(json, place);
    return DriverPlaceAnswer(
      place: object.required('place', GeoPoint.fromJson),
      at: object.required('at', readTime),
    );
  }

  final GeoPoint place;
  final DateTime at;

  Map<String, Object?> toJson() => {
    'place': place.toJson(),
    'at': at.toUtc().toIso8601String(),
  };
}

final class DriverProfile {
  const DriverProfile({required this.name, required this.language});

  factory DriverProfile.fromJson(
    Object? json, [
    String place = 'DriverProfile',
  ]) {
    final object = JsonObject(json, place);
    return DriverProfile(
      name: object.required('name', readText),
      language: object.required('language', Language.fromJson),
    );
  }

  final String name;
  final Language language;

  Map<String, Object?> toJson() => {
    'name': name,
    'language': language.toJson(),
  };
}

final class DriverStateAnswer {
  const DriverStateAnswer({
    required this.wish,
    required this.offlineAfterTrip,
    required this.isPresent,
    required this.holdsTrip,
    required this.sequence,
  });

  factory DriverStateAnswer.fromJson(
    Object? json, [
    String place = 'DriverStateAnswer',
  ]) {
    final object = JsonObject(json, place);
    return DriverStateAnswer(
      wish: object.required('wish', DriverWish.fromJson),
      offlineAfterTrip: object.required('offlineAfterTrip', readFlag),
      isPresent: object.required('isPresent', readFlag),
      holdsTrip: object.required('holdsTrip', readFlag),
      sequence: object.required('sequence', readInteger),
    );
  }

  final DriverWish wish;
  final bool offlineAfterTrip;
  final bool isPresent;
  final bool holdsTrip;
  final int sequence;

  Map<String, Object?> toJson() => {
    'wish': wish.toJson(),
    'offlineAfterTrip': offlineAfterTrip,
    'isPresent': isPresent,
    'holdsTrip': holdsTrip,
    'sequence': sequence,
  };
}

enum DriverWish {
  offline('Offline'),
  online('Online'),

  /// A value that this version of the app does not know. It is never sent.
  unknown('');

  const DriverWish(this.value);
  factory DriverWish.fromJson(Object? json, [String place = 'DriverWish']) {
    final value = readText(json, place);
    return values.firstWhere(
      (known) => known.value == value,
      orElse: () => unknown,
    );
  }

  /// As it stands in JSON.
  final String value;

  String toJson() => this == unknown
      ? throw StateError('An unknown DriverWish is never sent.')
      : value;
}

final class EndTripBody {
  const EndTripBody({this.pressedAt, this.sentAt});

  factory EndTripBody.fromJson(Object? json, [String place = 'EndTripBody']) {
    final object = JsonObject(json, place);
    return EndTripBody(
      pressedAt: object.optional('pressedAt', readTime),
      sentAt: object.optional('sentAt', readTime),
    );
  }

  final DateTime? pressedAt;
  final DateTime? sentAt;

  Map<String, Object?> toJson() => {
    'pressedAt': ?pressedAt?.toUtc().toIso8601String(),
    'sentAt': ?sentAt?.toUtc().toIso8601String(),
  };
}

final class EstimateFaresBody {
  const EstimateFaresBody({required this.pickup, required this.dropoff});

  factory EstimateFaresBody.fromJson(
    Object? json, [
    String place = 'EstimateFaresBody',
  ]) {
    final object = JsonObject(json, place);
    return EstimateFaresBody(
      pickup: object.required('pickup', GeoPoint.fromJson),
      dropoff: object.required('dropoff', GeoPoint.fromJson),
    );
  }

  final GeoPoint pickup;
  final GeoPoint dropoff;

  Map<String, Object?> toJson() => {
    'pickup': pickup.toJson(),
    'dropoff': dropoff.toJson(),
  };
}

final class FareEstimate {
  const FareEstimate({
    required this.id,
    required this.serviceTypeId,
    required this.name,
    required this.capacity,
    required this.fare,
  });

  factory FareEstimate.fromJson(Object? json, [String place = 'FareEstimate']) {
    final object = JsonObject(json, place);
    return FareEstimate(
      id: object.required('id', readText),
      serviceTypeId: object.required('serviceTypeId', readText),
      name: object.required('name', readText),
      capacity: object.required('capacity', readInteger),
      fare: object.required('fare', Money.fromJson),
    );
  }

  final String id;
  final String serviceTypeId;
  final String name;
  final int capacity;
  final Money fare;

  Map<String, Object?> toJson() => {
    'id': id,
    'serviceTypeId': serviceTypeId,
    'name': name,
    'capacity': capacity,
    'fare': fare.toJson(),
  };
}

final class FareEstimates {
  const FareEstimates({
    required this.distanceMetres,
    required this.durationSeconds,
    required this.line,
    required this.endsAt,
    required this.items,
  });

  factory FareEstimates.fromJson(
    Object? json, [
    String place = 'FareEstimates',
  ]) {
    final object = JsonObject(json, place);
    return FareEstimates(
      distanceMetres: object.required('distanceMetres', readInteger),
      durationSeconds: object.required('durationSeconds', readInteger),
      line: object.required('line', readText),
      endsAt: object.required('endsAt', readTime),
      items: object.required('items', readList(FareEstimate.fromJson)),
    );
  }

  final int distanceMetres;
  final int durationSeconds;
  final String line;
  final DateTime endsAt;
  final List<FareEstimate> items;

  Map<String, Object?> toJson() => {
    'distanceMetres': distanceMetres,
    'durationSeconds': durationSeconds,
    'line': line,
    'endsAt': endsAt.toUtc().toIso8601String(),
    'items': [for (final value in items) value.toJson()],
  };
}

final class FinalFareAnswer {
  const FinalFareAnswer({
    required this.total,
    required this.flagFall,
    required this.distance,
    required this.time,
    required this.minimum,
    required this.rounding,
    required this.distanceMetres,
    required this.durationSeconds,
    required this.distanceMethod,
  });

  factory FinalFareAnswer.fromJson(
    Object? json, [
    String place = 'FinalFareAnswer',
  ]) {
    final object = JsonObject(json, place);
    return FinalFareAnswer(
      total: object.required('total', Money.fromJson),
      flagFall: object.required('flagFall', Money.fromJson),
      distance: object.required('distance', Money.fromJson),
      time: object.required('time', Money.fromJson),
      minimum: object.required('minimum', Money.fromJson),
      rounding: object.required('rounding', Money.fromJson),
      distanceMetres: object.required('distanceMetres', readInteger),
      durationSeconds: object.required('durationSeconds', readInteger),
      distanceMethod: object.required(
        'distanceMethod',
        DistanceMethod.fromJson,
      ),
    );
  }

  final Money total;
  final Money flagFall;
  final Money distance;
  final Money time;
  final Money minimum;
  final Money rounding;
  final int distanceMetres;
  final int durationSeconds;
  final DistanceMethod distanceMethod;

  Map<String, Object?> toJson() => {
    'total': total.toJson(),
    'flagFall': flagFall.toJson(),
    'distance': distance.toJson(),
    'time': time.toJson(),
    'minimum': minimum.toJson(),
    'rounding': rounding.toJson(),
    'distanceMetres': distanceMetres,
    'durationSeconds': durationSeconds,
    'distanceMethod': distanceMethod.toJson(),
  };
}

/// A place in WGS84, in degrees with six decimals.
final class GeoPoint {
  const GeoPoint({required this.lat, required this.lng});

  factory GeoPoint.fromJson(Object? json, [String place = 'GeoPoint']) {
    final object = JsonObject(json, place);
    return GeoPoint(
      lat: object.required('lat', readNumber),
      lng: object.required('lng', readNumber),
    );
  }

  final double lat;
  final double lng;

  Map<String, Object?> toJson() => {'lat': lat, 'lng': lng};
}

final class InvoiceAnswer {
  const InvoiceAnswer({
    required this.number,
    required this.tripNumber,
    required this.issuedAt,
    required this.driverFirstName,
    required this.plate,
    required this.pickup,
    required this.dropoff,
    required this.distanceMetres,
    required this.durationSeconds,
    required this.flagFall,
    required this.distance,
    required this.time,
    required this.minimum,
    required this.rounding,
    required this.total,
    required this.paymentMethod,
    required this.received,
  });

  factory InvoiceAnswer.fromJson(
    Object? json, [
    String place = 'InvoiceAnswer',
  ]) {
    final object = JsonObject(json, place);
    return InvoiceAnswer(
      number: object.required('number', readInteger),
      tripNumber: object.required('tripNumber', readInteger),
      issuedAt: object.required('issuedAt', readTime),
      driverFirstName: object.nullable('driverFirstName', readText),
      plate: object.required('plate', readText),
      pickup: object.required('pickup', GeoPoint.fromJson),
      dropoff: object.required('dropoff', GeoPoint.fromJson),
      distanceMetres: object.required('distanceMetres', readInteger),
      durationSeconds: object.required('durationSeconds', readInteger),
      flagFall: object.required('flagFall', Money.fromJson),
      distance: object.required('distance', Money.fromJson),
      time: object.required('time', Money.fromJson),
      minimum: object.required('minimum', Money.fromJson),
      rounding: object.required('rounding', Money.fromJson),
      total: object.required('total', Money.fromJson),
      paymentMethod: object.required('paymentMethod', PaymentMethod.fromJson),
      received: object.required('received', Money.fromJson),
    );
  }

  final int number;
  final int tripNumber;
  final DateTime issuedAt;
  final String? driverFirstName;
  final String plate;
  final GeoPoint pickup;
  final GeoPoint dropoff;
  final int distanceMetres;
  final int durationSeconds;
  final Money flagFall;
  final Money distance;
  final Money time;
  final Money minimum;
  final Money rounding;
  final Money total;
  final PaymentMethod paymentMethod;
  final Money received;

  Map<String, Object?> toJson() => {
    'number': number,
    'tripNumber': tripNumber,
    'issuedAt': issuedAt.toUtc().toIso8601String(),
    'driverFirstName': driverFirstName,
    'plate': plate,
    'pickup': pickup.toJson(),
    'dropoff': dropoff.toJson(),
    'distanceMetres': distanceMetres,
    'durationSeconds': durationSeconds,
    'flagFall': flagFall.toJson(),
    'distance': distance.toJson(),
    'time': time.toJson(),
    'minimum': minimum.toJson(),
    'rounding': rounding.toJson(),
    'total': total.toJson(),
    'paymentMethod': paymentMethod.toJson(),
    'received': received.toJson(),
  };
}

enum Language {
  ar('ar'),
  en('en'),

  /// A value that this version of the app does not know. It is never sent.
  unknown('');

  const Language(this.value);
  factory Language.fromJson(Object? json, [String place = 'Language']) {
    final value = readText(json, place);
    return values.firstWhere(
      (known) => known.value == value,
      orElse: () => unknown,
    );
  }

  /// As it stands in JSON.
  final String value;

  String toJson() => this == unknown
      ? throw StateError('An unknown Language is never sent.')
      : value;
}

final class LocationBatchBody {
  const LocationBatchBody({required this.sentAt, required this.points});

  factory LocationBatchBody.fromJson(
    Object? json, [
    String place = 'LocationBatchBody',
  ]) {
    final object = JsonObject(json, place);
    return LocationBatchBody(
      sentAt: object.required('sentAt', readTime),
      points: object.required('points', readList(LocationPointBody.fromJson)),
    );
  }

  final DateTime sentAt;
  final List<LocationPointBody> points;

  Map<String, Object?> toJson() => {
    'sentAt': sentAt.toUtc().toIso8601String(),
    'points': [for (final value in points) value.toJson()],
  };
}

final class LocationPointBody {
  const LocationPointBody({
    required this.measuredAt,
    required this.place,
    this.accuracyMetres,
    this.speedMetresPerSecond,
    this.directionDegrees,
    required this.isMock,
  });

  factory LocationPointBody.fromJson(
    Object? json, [
    String place = 'LocationPointBody',
  ]) {
    final object = JsonObject(json, place);
    return LocationPointBody(
      measuredAt: object.required('measuredAt', readTime),
      place: object.required('place', GeoPoint.fromJson),
      accuracyMetres: object.optional('accuracyMetres', readInteger),
      speedMetresPerSecond: object.optional('speedMetresPerSecond', readNumber),
      directionDegrees: object.optional('directionDegrees', readNumber),
      isMock: object.required('isMock', readFlag),
    );
  }

  final DateTime measuredAt;
  final GeoPoint place;
  final int? accuracyMetres;
  final double? speedMetresPerSecond;
  final double? directionDegrees;
  final bool isMock;

  Map<String, Object?> toJson() => {
    'measuredAt': measuredAt.toUtc().toIso8601String(),
    'place': place.toJson(),
    'accuracyMetres': ?accuracyMetres,
    'speedMetresPerSecond': ?speedMetresPerSecond,
    'directionDegrees': ?directionDegrees,
    'isMock': isMock,
  };
}

final class LocationsReceived {
  const LocationsReceived({
    required this.newPoints,
    required this.knownPoints,
    required this.refusedPoints,
    required this.clockAheadSeconds,
  });

  factory LocationsReceived.fromJson(
    Object? json, [
    String place = 'LocationsReceived',
  ]) {
    final object = JsonObject(json, place);
    return LocationsReceived(
      newPoints: object.required('newPoints', readInteger),
      knownPoints: object.required('knownPoints', readInteger),
      refusedPoints: object.required('refusedPoints', readInteger),
      clockAheadSeconds: object.nullable('clockAheadSeconds', readInteger),
    );
  }

  final int newPoints;
  final int knownPoints;
  final int refusedPoints;
  final int? clockAheadSeconds;

  Map<String, Object?> toJson() => {
    'newPoints': newPoints,
    'knownPoints': knownPoints,
    'refusedPoints': refusedPoints,
    'clockAheadSeconds': clockAheadSeconds,
  };
}

/// An amount with its currency. The amount is a text, because a number could lose digits.
final class Money {
  const Money({required this.amount, required this.currency});

  factory Money.fromJson(Object? json, [String place = 'Money']) {
    final object = JsonObject(json, place);
    return Money(
      amount: object.required('amount', readText),
      currency: object.required('currency', readText),
    );
  }

  final String amount;
  final String currency;

  Map<String, Object?> toJson() => {'amount': amount, 'currency': currency};
}

final class NoShowAnswer {
  const NoShowAnswer({required this.possibleFrom, required this.reportedAt});

  factory NoShowAnswer.fromJson(Object? json, [String place = 'NoShowAnswer']) {
    final object = JsonObject(json, place);
    return NoShowAnswer(
      possibleFrom: object.required('possibleFrom', readTime),
      reportedAt: object.nullable('reportedAt', readTime),
    );
  }

  final DateTime possibleFrom;
  final DateTime? reportedAt;

  Map<String, Object?> toJson() => {
    'possibleFrom': possibleFrom.toUtc().toIso8601String(),
    'reportedAt': reportedAt?.toUtc().toIso8601String(),
  };
}

final class NotificationAnswer {
  const NotificationAnswer({
    required this.id,
    required this.kind,
    required this.text,
    required this.tripId,
    required this.occurredAt,
    required this.isRead,
  });

  factory NotificationAnswer.fromJson(
    Object? json, [
    String place = 'NotificationAnswer',
  ]) {
    final object = JsonObject(json, place);
    return NotificationAnswer(
      id: object.required('id', readText),
      kind: object.required('kind', readText),
      text: object.required('text', readText),
      tripId: object.nullable('tripId', readText),
      occurredAt: object.required('occurredAt', readTime),
      isRead: object.required('isRead', readFlag),
    );
  }

  final String id;
  final String kind;
  final String text;
  final String? tripId;
  final DateTime occurredAt;
  final bool isRead;

  Map<String, Object?> toJson() => {
    'id': id,
    'kind': kind,
    'text': text,
    'tripId': tripId,
    'occurredAt': occurredAt.toUtc().toIso8601String(),
    'isRead': isRead,
  };
}

final class NotificationListAnswer {
  const NotificationListAnswer({
    required this.items,
    required this.nextCursor,
    required this.unreadCount,
  });

  factory NotificationListAnswer.fromJson(
    Object? json, [
    String place = 'NotificationListAnswer',
  ]) {
    final object = JsonObject(json, place);
    return NotificationListAnswer(
      items: object.required('items', readList(NotificationAnswer.fromJson)),
      nextCursor: object.nullable('nextCursor', readText),
      unreadCount: object.required('unreadCount', readInteger),
    );
  }

  final List<NotificationAnswer> items;
  final String? nextCursor;
  final int unreadCount;

  Map<String, Object?> toJson() => {
    'items': [for (final value in items) value.toJson()],
    'nextCursor': nextCursor,
    'unreadCount': unreadCount,
  };
}

final class OfferAnswer {
  const OfferAnswer({
    required this.id,
    required this.deadline,
    required this.secondsLeft,
    required this.arrival,
    required this.pickup,
    required this.dropoff,
    required this.plannedRoute,
    required this.estimatedFare,
    required this.serviceType,
    required this.paymentMethod,
  });

  factory OfferAnswer.fromJson(Object? json, [String place = 'OfferAnswer']) {
    final object = JsonObject(json, place);
    return OfferAnswer(
      id: object.required('id', readText),
      deadline: object.required('deadline', readTime),
      secondsLeft: object.required('secondsLeft', readInteger),
      arrival: object.required('arrival', OfferArrivalAnswer.fromJson),
      pickup: object.required('pickup', GeoPoint.fromJson),
      dropoff: object.required('dropoff', GeoPoint.fromJson),
      plannedRoute: object.required('plannedRoute', OfferRouteAnswer.fromJson),
      estimatedFare: object.required('estimatedFare', Money.fromJson),
      serviceType: object.required('serviceType', readText),
      paymentMethod: object.required('paymentMethod', PaymentMethod.fromJson),
    );
  }

  final String id;
  final DateTime deadline;
  final int secondsLeft;
  final OfferArrivalAnswer arrival;
  final GeoPoint pickup;
  final GeoPoint dropoff;
  final OfferRouteAnswer plannedRoute;
  final Money estimatedFare;
  final String serviceType;
  final PaymentMethod paymentMethod;

  Map<String, Object?> toJson() => {
    'id': id,
    'deadline': deadline.toUtc().toIso8601String(),
    'secondsLeft': secondsLeft,
    'arrival': arrival.toJson(),
    'pickup': pickup.toJson(),
    'dropoff': dropoff.toJson(),
    'plannedRoute': plannedRoute.toJson(),
    'estimatedFare': estimatedFare.toJson(),
    'serviceType': serviceType,
    'paymentMethod': paymentMethod.toJson(),
  };
}

final class OfferArrivalAnswer {
  const OfferArrivalAnswer({
    required this.durationSeconds,
    required this.distanceMetres,
    required this.foundBy,
  });

  factory OfferArrivalAnswer.fromJson(
    Object? json, [
    String place = 'OfferArrivalAnswer',
  ]) {
    final object = JsonObject(json, place);
    return OfferArrivalAnswer(
      durationSeconds: object.nullable('durationSeconds', readInteger),
      distanceMetres: object.required('distanceMetres', readInteger),
      foundBy: object.required('foundBy', OfferOrdering.fromJson),
    );
  }

  final int? durationSeconds;
  final int distanceMetres;
  final OfferOrdering foundBy;

  Map<String, Object?> toJson() => {
    'durationSeconds': durationSeconds,
    'distanceMetres': distanceMetres,
    'foundBy': foundBy.toJson(),
  };
}

enum OfferOrdering {
  road('Road'),
  straightLine('StraightLine'),

  /// A value that this version of the app does not know. It is never sent.
  unknown('');

  const OfferOrdering(this.value);
  factory OfferOrdering.fromJson(
    Object? json, [
    String place = 'OfferOrdering',
  ]) {
    final value = readText(json, place);
    return values.firstWhere(
      (known) => known.value == value,
      orElse: () => unknown,
    );
  }

  /// As it stands in JSON.
  final String value;

  String toJson() => this == unknown
      ? throw StateError('An unknown OfferOrdering is never sent.')
      : value;
}

final class OfferRouteAnswer {
  const OfferRouteAnswer({
    required this.distanceMetres,
    required this.durationSeconds,
  });

  factory OfferRouteAnswer.fromJson(
    Object? json, [
    String place = 'OfferRouteAnswer',
  ]) {
    final object = JsonObject(json, place);
    return OfferRouteAnswer(
      distanceMetres: object.required('distanceMetres', readInteger),
      durationSeconds: object.required('durationSeconds', readInteger),
    );
  }

  final int distanceMetres;
  final int durationSeconds;

  Map<String, Object?> toJson() => {
    'distanceMetres': distanceMetres,
    'durationSeconds': durationSeconds,
  };
}

final class PastTripAnswer {
  const PastTripAnswer({
    required this.id,
    required this.number,
    required this.result,
    required this.requestedAt,
    required this.endedAt,
    required this.serviceTypeName,
    required this.pickup,
    required this.dropoff,
    required this.finalFare,
    required this.canBeRated,
  });

  factory PastTripAnswer.fromJson(
    Object? json, [
    String place = 'PastTripAnswer',
  ]) {
    final object = JsonObject(json, place);
    return PastTripAnswer(
      id: object.required('id', readText),
      number: object.required('number', readInteger),
      result: object.required('result', TripResult.fromJson),
      requestedAt: object.required('requestedAt', readTime),
      endedAt: object.required('endedAt', readTime),
      serviceTypeName: object.required('serviceTypeName', readText),
      pickup: object.nullable('pickup', GeoPoint.fromJson),
      dropoff: object.nullable('dropoff', GeoPoint.fromJson),
      finalFare: object.nullable('finalFare', Money.fromJson),
      canBeRated: object.nullable('canBeRated', readFlag),
    );
  }

  final String id;
  final int number;
  final TripResult result;
  final DateTime requestedAt;
  final DateTime endedAt;
  final String serviceTypeName;
  final GeoPoint? pickup;
  final GeoPoint? dropoff;
  final Money? finalFare;
  final bool? canBeRated;

  Map<String, Object?> toJson() => {
    'id': id,
    'number': number,
    'result': result.toJson(),
    'requestedAt': requestedAt.toUtc().toIso8601String(),
    'endedAt': endedAt.toUtc().toIso8601String(),
    'serviceTypeName': serviceTypeName,
    'pickup': pickup?.toJson(),
    'dropoff': dropoff?.toJson(),
    'finalFare': finalFare?.toJson(),
    'canBeRated': canBeRated,
  };
}

enum PaymentMethod {
  cash('Cash'),

  /// A value that this version of the app does not know. It is never sent.
  unknown('');

  const PaymentMethod(this.value);
  factory PaymentMethod.fromJson(
    Object? json, [
    String place = 'PaymentMethod',
  ]) {
    final value = readText(json, place);
    return values.firstWhere(
      (known) => known.value == value,
      orElse: () => unknown,
    );
  }

  /// As it stands in JSON.
  final String value;

  String toJson() => this == unknown
      ? throw StateError('An unknown PaymentMethod is never sent.')
      : value;
}

final class PlaceFound {
  const PlaceFound({required this.name, this.description, required this.place});

  factory PlaceFound.fromJson(Object? json, [String place = 'PlaceFound']) {
    final object = JsonObject(json, place);
    return PlaceFound(
      name: object.required('name', readText),
      description: object.optional('description', readText),
      place: object.required('place', GeoPoint.fromJson),
    );
  }

  final String name;
  final String? description;
  final GeoPoint place;

  Map<String, Object?> toJson() => {
    'name': name,
    'description': ?description,
    'place': place.toJson(),
  };
}

final class PlacesFound {
  const PlacesFound({required this.items, required this.complete});

  factory PlacesFound.fromJson(Object? json, [String place = 'PlacesFound']) {
    final object = JsonObject(json, place);
    return PlacesFound(
      items: object.required('items', readList(PlaceFound.fromJson)),
      complete: object.required('complete', readFlag),
    );
  }

  final List<PlaceFound> items;
  final bool complete;

  Map<String, Object?> toJson() => {
    'items': [for (final value in items) value.toJson()],
    'complete': complete,
  };
}

final class PlannedRouteAnswer {
  const PlannedRouteAnswer({
    required this.distanceMetres,
    required this.durationSeconds,
    required this.line,
  });

  factory PlannedRouteAnswer.fromJson(
    Object? json, [
    String place = 'PlannedRouteAnswer',
  ]) {
    final object = JsonObject(json, place);
    return PlannedRouteAnswer(
      distanceMetres: object.required('distanceMetres', readInteger),
      durationSeconds: object.required('durationSeconds', readInteger),
      line: object.required('line', readText),
    );
  }

  final int distanceMetres;
  final int durationSeconds;
  final String line;

  Map<String, Object?> toJson() => {
    'distanceMetres': distanceMetres,
    'durationSeconds': durationSeconds,
    'line': line,
  };
}

final class ProblemDocument {
  const ProblemDocument({
    required this.type,
    required this.title,
    required this.status,
    required this.detail,
    required this.code,
    required this.traceId,
    this.errors,
    this.attemptsLeft,
    this.distanceMetres,
    this.minimumVersion,
    this.downloadUrl,
  });

  factory ProblemDocument.fromJson(
    Object? json, [
    String place = 'ProblemDocument',
  ]) {
    final object = JsonObject(json, place);
    return ProblemDocument(
      type: object.required('type', readText),
      title: object.required('title', readText),
      status: object.required('status', readInteger),
      detail: object.required('detail', readText),
      code: object.required('code', readText),
      traceId: object.required('traceId', readText),
      errors: object.optional(
        'errors',
        readMap(readList(ProblemField.fromJson)),
      ),
      attemptsLeft: object.optional('attemptsLeft', readInteger),
      distanceMetres: object.optional('distanceMetres', readInteger),
      minimumVersion: object.optional('minimumVersion', readText),
      downloadUrl: object.optional('downloadUrl', readText),
    );
  }

  final String type;
  final String title;
  final int status;
  final String detail;
  final String code;
  final String traceId;
  final Map<String, List<ProblemField>>? errors;
  final int? attemptsLeft;
  final int? distanceMetres;
  final String? minimumVersion;
  final String? downloadUrl;

  Map<String, Object?> toJson() => {
    'type': type,
    'title': title,
    'status': status,
    'detail': detail,
    'code': code,
    'traceId': traceId,
    'errors': ?switch (errors) {
      null => null,
      final all => {
        for (final MapEntry(:key, :value) in all.entries)
          key: [for (final value in value) value.toJson()],
      },
    },
    'attemptsLeft': ?attemptsLeft,
    'distanceMetres': ?distanceMetres,
    'minimumVersion': ?minimumVersion,
    'downloadUrl': ?downloadUrl,
  };
}

final class ProblemField {
  const ProblemField({required this.code, required this.message});

  factory ProblemField.fromJson(Object? json, [String place = 'ProblemField']) {
    final object = JsonObject(json, place);
    return ProblemField(
      code: object.required('code', readText),
      message: object.required('message', readText),
    );
  }

  final String code;
  final String message;

  Map<String, Object?> toJson() => {'code': code, 'message': message};
}

enum PushServiceName {
  fcm('Fcm'),

  /// A value that this version of the app does not know. It is never sent.
  unknown('');

  const PushServiceName(this.value);
  factory PushServiceName.fromJson(
    Object? json, [
    String place = 'PushServiceName',
  ]) {
    final value = readText(json, place);
    return values.firstWhere(
      (known) => known.value == value,
      orElse: () => unknown,
    );
  }

  /// As it stands in JSON.
  final String value;

  String toJson() => this == unknown
      ? throw StateError('An unknown PushServiceName is never sent.')
      : value;
}

final class PushTokenBody {
  const PushTokenBody({required this.service, required this.token});

  factory PushTokenBody.fromJson(
    Object? json, [
    String place = 'PushTokenBody',
  ]) {
    final object = JsonObject(json, place);
    return PushTokenBody(
      service: object.required('service', PushServiceName.fromJson),
      token: object.required('token', readText),
    );
  }

  final PushServiceName service;
  final String token;

  Map<String, Object?> toJson() => {
    'service': service.toJson(),
    'token': token,
  };
}

final class RateTripBody {
  const RateTripBody({required this.stars, this.criteria, this.comment});

  factory RateTripBody.fromJson(Object? json, [String place = 'RateTripBody']) {
    final object = JsonObject(json, place);
    return RateTripBody(
      stars: object.required('stars', readInteger),
      criteria: object.optional('criteria', readList(CriterionMark.fromJson)),
      comment: object.optional('comment', readText),
    );
  }

  final int stars;
  final List<CriterionMark>? criteria;
  final String? comment;

  Map<String, Object?> toJson() => {
    'stars': stars,
    'criteria': ?switch (criteria) {
      null => null,
      final all => [for (final value in all) value.toJson()],
    },
    'comment': ?comment,
  };
}

final class RatingAnswer {
  const RatingAnswer({
    required this.stars,
    required this.criteria,
    required this.comment,
  });

  factory RatingAnswer.fromJson(Object? json, [String place = 'RatingAnswer']) {
    final object = JsonObject(json, place);
    return RatingAnswer(
      stars: object.required('stars', readInteger),
      criteria: object.required('criteria', readList(CriterionMark.fromJson)),
      comment: object.nullable('comment', readText),
    );
  }

  final int stars;
  final List<CriterionMark> criteria;
  final String? comment;

  Map<String, Object?> toJson() => {
    'stars': stars,
    'criteria': [for (final value in criteria) value.toJson()],
    'comment': comment,
  };
}

enum RatingCriterion {
  safeDriving('SafeDriving'),
  goodTreatment('GoodTreatment'),
  cleanVehicle('CleanVehicle'),
  punctuality('Punctuality'),

  /// A value that this version of the app does not know. It is never sent.
  unknown('');

  const RatingCriterion(this.value);
  factory RatingCriterion.fromJson(
    Object? json, [
    String place = 'RatingCriterion',
  ]) {
    final value = readText(json, place);
    return values.firstWhere(
      (known) => known.value == value,
      orElse: () => unknown,
    );
  }

  /// As it stands in JSON.
  final String value;

  String toJson() => this == unknown
      ? throw StateError('An unknown RatingCriterion is never sent.')
      : value;
}

final class ReadNotificationsBody {
  const ReadNotificationsBody({required this.upTo});

  factory ReadNotificationsBody.fromJson(
    Object? json, [
    String place = 'ReadNotificationsBody',
  ]) {
    final object = JsonObject(json, place);
    return ReadNotificationsBody(upTo: object.required('upTo', readText));
  }

  final String upTo;

  Map<String, Object?> toJson() => {'upTo': upTo};
}

final class RefreshTokensBody {
  const RefreshTokensBody({required this.refreshToken, required this.deviceId});

  factory RefreshTokensBody.fromJson(
    Object? json, [
    String place = 'RefreshTokensBody',
  ]) {
    final object = JsonObject(json, place);
    return RefreshTokensBody(
      refreshToken: object.required('refreshToken', readText),
      deviceId: object.required('deviceId', readText),
    );
  }

  final String refreshToken;
  final String deviceId;

  Map<String, Object?> toJson() => {
    'refreshToken': refreshToken,
    'deviceId': deviceId,
  };
}

final class RegisterRiderBody {
  const RegisterRiderBody({required this.name});

  factory RegisterRiderBody.fromJson(
    Object? json, [
    String place = 'RegisterRiderBody',
  ]) {
    final object = JsonObject(json, place);
    return RegisterRiderBody(name: object.required('name', readText));
  }

  final String name;

  Map<String, Object?> toJson() => {'name': name};
}

final class RequestCodeBody {
  const RequestCodeBody({required this.phone});

  factory RequestCodeBody.fromJson(
    Object? json, [
    String place = 'RequestCodeBody',
  ]) {
    final object = JsonObject(json, place);
    return RequestCodeBody(phone: object.required('phone', readText));
  }

  final String phone;

  Map<String, Object?> toJson() => {'phone': phone};
}

final class RequestDeletionCodeBody {
  const RequestDeletionCodeBody({required this.phone});

  factory RequestDeletionCodeBody.fromJson(
    Object? json, [
    String place = 'RequestDeletionCodeBody',
  ]) {
    final object = JsonObject(json, place);
    return RequestDeletionCodeBody(phone: object.required('phone', readText));
  }

  final String phone;

  Map<String, Object?> toJson() => {'phone': phone};
}

final class RequestTripBody {
  const RequestTripBody({
    required this.estimateId,
    required this.paymentMethod,
  });

  factory RequestTripBody.fromJson(
    Object? json, [
    String place = 'RequestTripBody',
  ]) {
    final object = JsonObject(json, place);
    return RequestTripBody(
      estimateId: object.required('estimateId', readText),
      paymentMethod: object.required('paymentMethod', PaymentMethod.fromJson),
    );
  }

  final String estimateId;
  final PaymentMethod paymentMethod;

  Map<String, Object?> toJson() => {
    'estimateId': estimateId,
    'paymentMethod': paymentMethod.toJson(),
  };
}

final class RiderConsents {
  const RiderConsents({required this.accountState, required this.documents});

  factory RiderConsents.fromJson(
    Object? json, [
    String place = 'RiderConsents',
  ]) {
    final object = JsonObject(json, place);
    return RiderConsents(
      accountState: object.required('accountState', AccountState.fromJson),
      documents: object.required(
        'documents',
        readList(DocumentConsent.fromJson),
      ),
    );
  }

  final AccountState accountState;
  final List<DocumentConsent> documents;

  Map<String, Object?> toJson() => {
    'accountState': accountState.toJson(),
    'documents': [for (final value in documents) value.toJson()],
  };
}

final class RiderProfile {
  const RiderProfile({
    required this.name,
    required this.language,
    required this.accountState,
  });

  factory RiderProfile.fromJson(Object? json, [String place = 'RiderProfile']) {
    final object = JsonObject(json, place);
    return RiderProfile(
      name: object.nullable('name', readText),
      language: object.required('language', Language.fromJson),
      accountState: object.required('accountState', AccountState.fromJson),
    );
  }

  final String? name;
  final Language language;
  final AccountState accountState;

  Map<String, Object?> toJson() => {
    'name': name,
    'language': language.toJson(),
    'accountState': accountState.toJson(),
  };
}

final class RouteFound {
  const RouteFound({
    required this.distanceMetres,
    required this.durationSeconds,
    required this.line,
  });

  factory RouteFound.fromJson(Object? json, [String place = 'RouteFound']) {
    final object = JsonObject(json, place);
    return RouteFound(
      distanceMetres: object.required('distanceMetres', readInteger),
      durationSeconds: object.required('durationSeconds', readInteger),
      line: object.required('line', readText),
    );
  }

  final int distanceMetres;
  final int durationSeconds;
  final String line;

  Map<String, Object?> toJson() => {
    'distanceMetres': distanceMetres,
    'durationSeconds': durationSeconds,
    'line': line,
  };
}

final class SaveAddressBody {
  const SaveAddressBody({
    required this.id,
    required this.type,
    required this.place,
    this.description,
  });

  factory SaveAddressBody.fromJson(
    Object? json, [
    String place = 'SaveAddressBody',
  ]) {
    final object = JsonObject(json, place);
    return SaveAddressBody(
      id: object.required('id', readText),
      type: object.required('type', AddressType.fromJson),
      place: object.required('place', GeoPoint.fromJson),
      description: object.optional('description', readText),
    );
  }

  final String id;
  final AddressType type;
  final GeoPoint place;
  final String? description;

  Map<String, Object?> toJson() => {
    'id': id,
    'type': type.toJson(),
    'place': place.toJson(),
    'description': ?description,
  };
}

final class SavedAddressAnswer {
  const SavedAddressAnswer({
    required this.id,
    required this.type,
    required this.place,
    required this.description,
    required this.createdAt,
    required this.changedAt,
  });

  factory SavedAddressAnswer.fromJson(
    Object? json, [
    String place = 'SavedAddressAnswer',
  ]) {
    final object = JsonObject(json, place);
    return SavedAddressAnswer(
      id: object.required('id', readText),
      type: object.required('type', AddressType.fromJson),
      place: object.required('place', GeoPoint.fromJson),
      description: object.required('description', readText),
      createdAt: object.required('createdAt', readTime),
      changedAt: object.required('changedAt', readTime),
    );
  }

  final String id;
  final AddressType type;
  final GeoPoint place;
  final String description;
  final DateTime createdAt;
  final DateTime changedAt;

  Map<String, Object?> toJson() => {
    'id': id,
    'type': type.toJson(),
    'place': place.toJson(),
    'description': description,
    'createdAt': createdAt.toUtc().toIso8601String(),
    'changedAt': changedAt.toUtc().toIso8601String(),
  };
}

final class SavedAddressesAnswer {
  const SavedAddressesAnswer({required this.items});

  factory SavedAddressesAnswer.fromJson(
    Object? json, [
    String place = 'SavedAddressesAnswer',
  ]) {
    final object = JsonObject(json, place);
    return SavedAddressesAnswer(
      items: object.required('items', readList(SavedAddressAnswer.fromJson)),
    );
  }

  final List<SavedAddressAnswer> items;

  Map<String, Object?> toJson() => {
    'items': [for (final value in items) value.toJson()],
  };
}

final class SessionTokens {
  const SessionTokens({
    required this.accessToken,
    required this.accessTokenEndsInSeconds,
    required this.refreshToken,
    required this.refreshTokenEndsInSeconds,
  });

  factory SessionTokens.fromJson(
    Object? json, [
    String place = 'SessionTokens',
  ]) {
    final object = JsonObject(json, place);
    return SessionTokens(
      accessToken: object.required('accessToken', readText),
      accessTokenEndsInSeconds: object.required(
        'accessTokenEndsInSeconds',
        readInteger,
      ),
      refreshToken: object.required('refreshToken', readText),
      refreshTokenEndsInSeconds: object.required(
        'refreshTokenEndsInSeconds',
        readInteger,
      ),
    );
  }

  final String accessToken;
  final int accessTokenEndsInSeconds;
  final String refreshToken;
  final int refreshTokenEndsInSeconds;

  Map<String, Object?> toJson() => {
    'accessToken': accessToken,
    'accessTokenEndsInSeconds': accessTokenEndsInSeconds,
    'refreshToken': refreshToken,
    'refreshTokenEndsInSeconds': refreshTokenEndsInSeconds,
  };
}

final class SignedIn {
  const SignedIn({required this.tokens, required this.accountState});

  factory SignedIn.fromJson(Object? json, [String place = 'SignedIn']) {
    final object = JsonObject(json, place);
    return SignedIn(
      tokens: object.required('tokens', SessionTokens.fromJson),
      accountState: object.required('accountState', AccountState.fromJson),
    );
  }

  final SessionTokens tokens;
  final AccountState accountState;

  Map<String, Object?> toJson() => {
    'tokens': tokens.toJson(),
    'accountState': accountState.toJson(),
  };
}

final class StartTripBody {
  const StartTripBody({required this.code});

  factory StartTripBody.fromJson(
    Object? json, [
    String place = 'StartTripBody',
  ]) {
    final object = JsonObject(json, place);
    return StartTripBody(code: object.required('code', readText));
  }

  final String code;

  Map<String, Object?> toJson() => {'code': code};
}

enum TripActorKind {
  rider('Rider'),
  driver('Driver'),
  staff('Staff'),
  system('System'),

  /// A value that this version of the app does not know. It is never sent.
  unknown('');

  const TripActorKind(this.value);
  factory TripActorKind.fromJson(
    Object? json, [
    String place = 'TripActorKind',
  ]) {
    final value = readText(json, place);
    return values.firstWhere(
      (known) => known.value == value,
      orElse: () => unknown,
    );
  }

  /// As it stands in JSON.
  final String value;

  String toJson() => this == unknown
      ? throw StateError('An unknown TripActorKind is never sent.')
      : value;
}

final class TripAnswer {
  const TripAnswer({
    required this.id,
    required this.number,
    required this.state,
    required this.sequence,
    required this.moments,
    required this.pickup,
    required this.dropoff,
    required this.plannedRoute,
    required this.serviceType,
    required this.estimatedFare,
    required this.paymentMethod,
    this.vehicle,
    this.driver,
    this.rider,
    this.code,
    this.codeEntry,
    this.driverPlace,
    this.finalFare,
    this.collectedCash,
    this.invoiceNumber,
    this.rating,
    this.ratingOpenUntil,
    this.cancellation,
    this.noShow,
  });

  factory TripAnswer.fromJson(Object? json, [String place = 'TripAnswer']) {
    final object = JsonObject(json, place);
    return TripAnswer(
      id: object.required('id', readText),
      number: object.required('number', readInteger),
      state: object.required('state', TripState.fromJson),
      sequence: object.required('sequence', readInteger),
      moments: object.required('moments', TripMoments.fromJson),
      pickup: object.required('pickup', GeoPoint.fromJson),
      dropoff: object.required('dropoff', GeoPoint.fromJson),
      plannedRoute: object.required(
        'plannedRoute',
        PlannedRouteAnswer.fromJson,
      ),
      serviceType: object.required(
        'serviceType',
        TripServiceTypeAnswer.fromJson,
      ),
      estimatedFare: object.required('estimatedFare', Money.fromJson),
      paymentMethod: object.required('paymentMethod', PaymentMethod.fromJson),
      vehicle: object.optional('vehicle', TripVehicleAnswer.fromJson),
      driver: object.optional('driver', TripDriverAnswer.fromJson),
      rider: object.optional('rider', TripRiderAnswer.fromJson),
      code: object.optional('code', readText),
      codeEntry: object.optional('codeEntry', CodeEntryAnswer.fromJson),
      driverPlace: object.optional('driverPlace', DriverPlaceAnswer.fromJson),
      finalFare: object.optional('finalFare', FinalFareAnswer.fromJson),
      collectedCash: object.optional(
        'collectedCash',
        CollectedCashAnswer.fromJson,
      ),
      invoiceNumber: object.optional('invoiceNumber', readInteger),
      rating: object.optional('rating', RatingAnswer.fromJson),
      ratingOpenUntil: object.optional('ratingOpenUntil', readTime),
      cancellation: object.optional(
        'cancellation',
        CancellationAnswer.fromJson,
      ),
      noShow: object.optional('noShow', NoShowAnswer.fromJson),
    );
  }

  final String id;
  final int number;
  final TripState state;
  final int sequence;
  final TripMoments moments;
  final GeoPoint pickup;
  final GeoPoint dropoff;
  final PlannedRouteAnswer plannedRoute;
  final TripServiceTypeAnswer serviceType;
  final Money estimatedFare;
  final PaymentMethod paymentMethod;
  final TripVehicleAnswer? vehicle;
  final TripDriverAnswer? driver;
  final TripRiderAnswer? rider;
  final String? code;
  final CodeEntryAnswer? codeEntry;
  final DriverPlaceAnswer? driverPlace;
  final FinalFareAnswer? finalFare;
  final CollectedCashAnswer? collectedCash;
  final int? invoiceNumber;
  final RatingAnswer? rating;
  final DateTime? ratingOpenUntil;
  final CancellationAnswer? cancellation;
  final NoShowAnswer? noShow;

  Map<String, Object?> toJson() => {
    'id': id,
    'number': number,
    'state': state.toJson(),
    'sequence': sequence,
    'moments': moments.toJson(),
    'pickup': pickup.toJson(),
    'dropoff': dropoff.toJson(),
    'plannedRoute': plannedRoute.toJson(),
    'serviceType': serviceType.toJson(),
    'estimatedFare': estimatedFare.toJson(),
    'paymentMethod': paymentMethod.toJson(),
    'vehicle': ?vehicle?.toJson(),
    'driver': ?driver?.toJson(),
    'rider': ?rider?.toJson(),
    'code': ?code,
    'codeEntry': ?codeEntry?.toJson(),
    'driverPlace': ?driverPlace?.toJson(),
    'finalFare': ?finalFare?.toJson(),
    'collectedCash': ?collectedCash?.toJson(),
    'invoiceNumber': ?invoiceNumber,
    'rating': ?rating?.toJson(),
    'ratingOpenUntil': ?ratingOpenUntil?.toUtc().toIso8601String(),
    'cancellation': ?cancellation?.toJson(),
    'noShow': ?noShow?.toJson(),
  };
}

final class TripDriverAnswer {
  const TripDriverAnswer({
    required this.firstName,
    required this.averageRating,
    required this.phone,
  });

  factory TripDriverAnswer.fromJson(
    Object? json, [
    String place = 'TripDriverAnswer',
  ]) {
    final object = JsonObject(json, place);
    return TripDriverAnswer(
      firstName: object.nullable('firstName', readText),
      averageRating: object.nullable('averageRating', readNumber),
      phone: object.nullable('phone', readText),
    );
  }

  final String? firstName;
  final double? averageRating;
  final String? phone;

  Map<String, Object?> toJson() => {
    'firstName': firstName,
    'averageRating': averageRating,
    'phone': phone,
  };
}

final class TripHistoryAnswer {
  const TripHistoryAnswer({required this.items, required this.nextCursor});

  factory TripHistoryAnswer.fromJson(
    Object? json, [
    String place = 'TripHistoryAnswer',
  ]) {
    final object = JsonObject(json, place);
    return TripHistoryAnswer(
      items: object.required('items', readList(PastTripAnswer.fromJson)),
      nextCursor: object.nullable('nextCursor', readText),
    );
  }

  final List<PastTripAnswer> items;
  final String? nextCursor;

  Map<String, Object?> toJson() => {
    'items': [for (final value in items) value.toJson()],
    'nextCursor': nextCursor,
  };
}

final class TripMoments {
  const TripMoments({
    required this.requestedAt,
    required this.searchingAt,
    required this.acceptedAt,
    required this.arrivedAt,
    required this.startedAt,
    required this.endedAt,
    required this.completedAt,
    required this.cancelledAt,
    required this.noDriverFoundAt,
  });

  factory TripMoments.fromJson(Object? json, [String place = 'TripMoments']) {
    final object = JsonObject(json, place);
    return TripMoments(
      requestedAt: object.required('requestedAt', readTime),
      searchingAt: object.nullable('searchingAt', readTime),
      acceptedAt: object.nullable('acceptedAt', readTime),
      arrivedAt: object.nullable('arrivedAt', readTime),
      startedAt: object.nullable('startedAt', readTime),
      endedAt: object.nullable('endedAt', readTime),
      completedAt: object.nullable('completedAt', readTime),
      cancelledAt: object.nullable('cancelledAt', readTime),
      noDriverFoundAt: object.nullable('noDriverFoundAt', readTime),
    );
  }

  final DateTime requestedAt;
  final DateTime? searchingAt;
  final DateTime? acceptedAt;
  final DateTime? arrivedAt;
  final DateTime? startedAt;
  final DateTime? endedAt;
  final DateTime? completedAt;
  final DateTime? cancelledAt;
  final DateTime? noDriverFoundAt;

  Map<String, Object?> toJson() => {
    'requestedAt': requestedAt.toUtc().toIso8601String(),
    'searchingAt': searchingAt?.toUtc().toIso8601String(),
    'acceptedAt': acceptedAt?.toUtc().toIso8601String(),
    'arrivedAt': arrivedAt?.toUtc().toIso8601String(),
    'startedAt': startedAt?.toUtc().toIso8601String(),
    'endedAt': endedAt?.toUtc().toIso8601String(),
    'completedAt': completedAt?.toUtc().toIso8601String(),
    'cancelledAt': cancelledAt?.toUtc().toIso8601String(),
    'noDriverFoundAt': noDriverFoundAt?.toUtc().toIso8601String(),
  };
}

enum TripResult {
  completed('Completed'),
  cancelled('Cancelled'),
  noDriverFound('NoDriverFound'),
  givenBack('GivenBack'),

  /// A value that this version of the app does not know. It is never sent.
  unknown('');

  const TripResult(this.value);
  factory TripResult.fromJson(Object? json, [String place = 'TripResult']) {
    final value = readText(json, place);
    return values.firstWhere(
      (known) => known.value == value,
      orElse: () => unknown,
    );
  }

  /// As it stands in JSON.
  final String value;

  String toJson() => this == unknown
      ? throw StateError('An unknown TripResult is never sent.')
      : value;
}

final class TripRiderAnswer {
  const TripRiderAnswer({required this.firstName, required this.phone});

  factory TripRiderAnswer.fromJson(
    Object? json, [
    String place = 'TripRiderAnswer',
  ]) {
    final object = JsonObject(json, place);
    return TripRiderAnswer(
      firstName: object.nullable('firstName', readText),
      phone: object.nullable('phone', readText),
    );
  }

  final String? firstName;
  final String? phone;

  Map<String, Object?> toJson() => {'firstName': firstName, 'phone': phone};
}

final class TripServiceTypeAnswer {
  const TripServiceTypeAnswer({
    required this.id,
    required this.name,
    required this.capacity,
  });

  factory TripServiceTypeAnswer.fromJson(
    Object? json, [
    String place = 'TripServiceTypeAnswer',
  ]) {
    final object = JsonObject(json, place);
    return TripServiceTypeAnswer(
      id: object.required('id', readText),
      name: object.required('name', readText),
      capacity: object.required('capacity', readInteger),
    );
  }

  final String id;
  final String name;
  final int capacity;

  Map<String, Object?> toJson() => {
    'id': id,
    'name': name,
    'capacity': capacity,
  };
}

enum TripState {
  requested('Requested'),
  searching('Searching'),
  accepted('Accepted'),
  arrived('Arrived'),
  inProgress('InProgress'),
  awaitingPayment('AwaitingPayment'),
  completed('Completed'),
  cancelled('Cancelled'),
  noDriverFound('NoDriverFound'),

  /// A value that this version of the app does not know. It is never sent.
  unknown('');

  const TripState(this.value);
  factory TripState.fromJson(Object? json, [String place = 'TripState']) {
    final value = readText(json, place);
    return values.firstWhere(
      (known) => known.value == value,
      orElse: () => unknown,
    );
  }

  /// As it stands in JSON.
  final String value;

  String toJson() => this == unknown
      ? throw StateError('An unknown TripState is never sent.')
      : value;
}

final class TripVehicleAnswer {
  const TripVehicleAnswer({
    required this.plate,
    required this.typeName,
    required this.colour,
    required this.colourName,
    required this.mark,
  });

  factory TripVehicleAnswer.fromJson(
    Object? json, [
    String place = 'TripVehicleAnswer',
  ]) {
    final object = JsonObject(json, place);
    return TripVehicleAnswer(
      plate: object.required('plate', readText),
      typeName: object.required('typeName', readText),
      colour: object.required('colour', VehicleColour.fromJson),
      colourName: object.required('colourName', readText),
      mark: object.nullable('mark', readText),
    );
  }

  final String plate;
  final String typeName;
  final VehicleColour colour;
  final String colourName;
  final String? mark;

  Map<String, Object?> toJson() => {
    'plate': plate,
    'typeName': typeName,
    'colour': colour.toJson(),
    'colourName': colourName,
    'mark': mark,
  };
}

final class UnreadAnswer {
  const UnreadAnswer({required this.unreadCount});

  factory UnreadAnswer.fromJson(Object? json, [String place = 'UnreadAnswer']) {
    final object = JsonObject(json, place);
    return UnreadAnswer(
      unreadCount: object.required('unreadCount', readInteger),
    );
  }

  final int unreadCount;

  Map<String, Object?> toJson() => {'unreadCount': unreadCount};
}

enum VehicleColour {
  white('White'),
  black('Black'),
  silver('Silver'),
  grey('Grey'),
  yellow('Yellow'),
  red('Red'),
  blue('Blue'),
  green('Green'),
  brown('Brown'),
  beige('Beige'),
  orange('Orange'),
  gold('Gold'),

  /// A value that this version of the app does not know. It is never sent.
  unknown('');

  const VehicleColour(this.value);
  factory VehicleColour.fromJson(
    Object? json, [
    String place = 'VehicleColour',
  ]) {
    final value = readText(json, place);
    return values.firstWhere(
      (known) => known.value == value,
      orElse: () => unknown,
    );
  }

  /// As it stands in JSON.
  final String value;

  String toJson() => this == unknown
      ? throw StateError('An unknown VehicleColour is never sent.')
      : value;
}

final class VerifyCodeBody {
  const VerifyCodeBody({
    required this.phone,
    required this.code,
    required this.deviceId,
  });

  factory VerifyCodeBody.fromJson(
    Object? json, [
    String place = 'VerifyCodeBody',
  ]) {
    final object = JsonObject(json, place);
    return VerifyCodeBody(
      phone: object.required('phone', readText),
      code: object.required('code', readText),
      deviceId: object.required('deviceId', readText),
    );
  }

  final String phone;
  final String code;
  final String deviceId;

  Map<String, Object?> toJson() => {
    'phone': phone,
    'code': code,
    'deviceId': deviceId,
  };
}
