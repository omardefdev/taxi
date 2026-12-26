// Written by tools/client.py from api/openapi.v1.json. Never change it by hand:
//   python tools/client.py write

import 'package:taxi_core/src/network/api_operation.dart';
import 'package:taxi_core/src/network/json_reader.dart';

/// Every operation of the interface.
abstract final class Operations {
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
  static const getDriverProfile = ApiOperation(
    'GetDriverProfile',
    'GET',
    '/api/v1/driver/profile',
    needsSession: true,
  );
  static const getRiderProfile = ApiOperation(
    'GetRiderProfile',
    'GET',
    '/api/v1/rider/profile',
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
  static const requestCode = ApiOperation(
    'RequestCode',
    'POST',
    '/api/v1/auth/otp/request',
    needsSession: false,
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
  static const verifyCode = ApiOperation(
    'VerifyCode',
    'POST',
    '/api/v1/auth/otp/verify',
    needsSession: false,
  );
  static const all = [
    changeDriverProfile,
    changeRiderProfile,
    estimateFares,
    findAddress,
    findRoute,
    getAppConfig,
    getDriverProfile,
    getRiderProfile,
    refreshTokens,
    registerRider,
    requestCode,
    searchPlaces,
    sendLocations,
    signOut,
    verifyCode,
  ];
}

/// The interface of the server, with one method per operation. Every failure is an `ApiFailure`.
final class TaxiClient {
  const TaxiClient(this._sender);
  final ApiSender _sender;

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

  /// The name and the language of the own account.
  Future<DriverProfile> getDriverProfile() =>
      _sender.send(Operations.getDriverProfile, DriverProfile.fromJson);

  /// The name, the language and the state of the own account.
  Future<RiderProfile> getRiderProfile() =>
      _sender.send(Operations.getRiderProfile, RiderProfile.fromJson);

  /// Replaces both tokens. An old refresh token ends the session, except a repetition within 60 seconds.
  Future<SessionTokens> refreshTokens(RefreshTokensBody body) => _sender.send(
    Operations.refreshTokens,
    SessionTokens.fromJson,
    body: body.toJson(),
  );

  /// Finishes the registration with a name, and the account becomes Active. For an active rider it changes nothing.
  Future<RiderProfile> registerRider(RegisterRiderBody body) => _sender.send(
    Operations.registerRider,
    RiderProfile.fromJson,
    body: body.toJson(),
  );

  /// Sends a verification code by SMS. The rider app speaks of riders, and the driver app of drivers.
  Future<CodeSent> requestCode(RequestCodeBody body) => _sender.send(
    Operations.requestCode,
    CodeSent.fromJson,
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

  /// Takes the locations that the phone of the driver measured. A point with a time that is known already is not stored again, so the same batch may be sent twice.
  Future<LocationsReceived> sendLocations(LocationBatchBody body) =>
      _sender.send(
        Operations.sendLocations,
        LocationsReceived.fromJson,
        body: body.toJson(),
      );

  /// Ends this session. The other devices stay signed in.
  Future<void> signOut() => _sender.send(Operations.signOut, readNothing);

  /// Opens a session on this device with the code of the SMS. A new number in the rider app gets an account.
  Future<SignedIn> verifyCode(VerifyCodeBody body) => _sender.send(
    Operations.verifyCode,
    SignedIn.fromJson,
    body: body.toJson(),
  );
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
  const LocationsReceived({required this.newPoints, required this.knownPoints});

  factory LocationsReceived.fromJson(
    Object? json, [
    String place = 'LocationsReceived',
  ]) {
    final object = JsonObject(json, place);
    return LocationsReceived(
      newPoints: object.required('newPoints', readInteger),
      knownPoints: object.required('knownPoints', readInteger),
    );
  }

  final int newPoints;
  final int knownPoints;

  Map<String, Object?> toJson() => {
    'newPoints': newPoints,
    'knownPoints': knownPoints,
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
