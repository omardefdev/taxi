import 'dart:convert';
import 'dart:io';

import 'package:flutter_test/flutter_test.dart';
import 'package:taxi_core/src/client/realtime_events.dart' show Realtime;
import 'package:taxi_core/taxi_core.dart';

const _tokens = SessionTokens(
  accessToken: 'a',
  accessTokenEndsInSeconds: 900,
  refreshToken: 'r',
  refreshTokenEndsInSeconds: 2592000,
);

void main() {
  test('every operation of the description has its method', () async {
    final sent = <String, String>{};
    final client = TaxiClient(_Notes(sent));
    final calls = <Future<Object?> Function()>[
      () => client.acceptDocument(
        const AcceptDocumentBody(type: DocumentType.terms, number: 1),
      ),
      () => client.acceptOffer(id: 'o', idempotencyKey: 'k'),
      () => client.arriveAtPickup(id: 't'),
      () => client.cancelTrip(
        const CancelTripBody(reason: CancellationReason.riderChangedMind),
        id: 't',
      ),
      () => client.changeDriverProfile(
        const ChangeDriverProfileBody(language: Language.en),
      ),
      () => client.changeRiderProfile(const ChangeRiderProfileBody(name: 'x')),
      () => client.changeSavedAddress(
        const ChangeSavedAddressBody(type: AddressType.work),
        id: 'a',
      ),
      () => client.confirmCashPayment(
        const ConfirmCashBody(
          received: Money(amount: '380.00', currency: 'SYP'),
        ),
        id: 't',
        idempotencyKey: 'k',
      ),
      () => client.deleteAccount(const DeleteAccountBody(code: '1')),
      () => client.deleteAccountOfNumber(
        const DeleteAccountOfNumberBody(phone: 'p', code: '1'),
      ),
      () => client.deleteSavedAddress(id: 'a'),
      () => client.endTrip(id: 't'),
      () => client.estimateFares(
        const EstimateFaresBody(
          pickup: GeoPoint(lat: 33.5, lng: 36.3),
          dropoff: GeoPoint(lat: 33.6, lng: 36),
        ),
      ),
      () => client.findAddress(lat: 33.5, lng: 36.3),
      () => client.findRoute(
        fromLat: 33.5,
        fromLng: 36.3,
        toLat: 33.6,
        toLng: 36,
      ),
      client.getAppConfig,
      client.getCurrentOffer,
      () => client.getDocument(type: 'terms'),
      client.getDriverProfile,
      client.getDriverState,
      () => client.getInvoice(id: 't'),
      client.getRiderConsents,
      client.getRiderProfile,
      () => client.getTrip(id: 't'),
      client.requestDeletionCode,
      () => client.requestDeletionCodeOfNumber(
        const RequestDeletionCodeBody(phone: 'p'),
      ),
      client.goOffline,
      client.goOnline,
      client.listCurrentTrips,
      client.listDriverNotifications,
      client.listRiderNotifications,
      client.listSavedAddresses,
      client.listTrips,
      () => client.rateTrip(const RateTripBody(stars: 5), id: 't'),
      () => client.readDriverNotifications(
        const ReadNotificationsBody(upTo: 'n'),
      ),
      () =>
          client.readRiderNotifications(const ReadNotificationsBody(upTo: 'n')),
      () => client.refreshTokens(
        const RefreshTokensBody(refreshToken: 'r', deviceId: 'd'),
      ),
      () => client.registerRider(const RegisterRiderBody(name: 'x')),
      () => client.rejectOffer(id: 'o'),
      client.removePushToken,
      () => client.reportNoShow(id: 't'),
      () => client.requestCode(const RequestCodeBody(phone: 'x')),
      () => client.requestTrip(
        const RequestTripBody(
          estimateId: 'e',
          paymentMethod: PaymentMethod.cash,
        ),
        idempotencyKey: 'k',
      ),
      () => client.saveAddress(
        const SaveAddressBody(
          id: 'a',
          type: AddressType.home,
          place: GeoPoint(lat: 33.5, lng: 36.3),
        ),
      ),
      () => client.searchPlaces(q: 'x'),
      () => client.sendLocations(
        LocationBatchBody(sentAt: DateTime.utc(2027), points: const []),
      ),
      client.signOut,
      () => client.startTrip(const StartTripBody(code: '0000'), id: 't'),
      () => client.storePushToken(
        const PushTokenBody(service: PushServiceName.fcm, token: 'x'),
      ),
      () => client.verifyCode(
        const VerifyCodeBody(phone: 'x', code: 'x', deviceId: 'd'),
      ),
    ];
    for (final call in calls) {
      await expectLater(call(), throwsA(isA<_Noted>()));
    }

    expect(sent, _described());
    expect({
      for (final operation in Operations.all)
        operation.id: '${operation.method} ${operation.path}',
    }, _described());
  });

  test('the end of a ride sends its two times in UTC, or no body', () async {
    final bodies = <Object?>[];
    final client = TaxiClient(_Notes({}, bodies));
    final pressed = DateTime.utc(2027, 1, 12, 9, 30, 5, 250);
    for (final body in [
      null,
      EndTripBody(
        pressedAt: pressed.toLocal(),
        sentAt: pressed.add(const Duration(seconds: 4)),
      ),
    ]) {
      await expectLater(
        client.endTrip(id: 't', body: body),
        throwsA(isA<_Noted>()),
      );
    }

    expect(bodies, [
      null,
      {
        'pressedAt': '2027-01-12T09:30:05.250Z',
        'sentAt': '2027-01-12T09:30:09.250Z',
      },
    ]);
  });

  test('an unknown value of an enumeration reads as unknown', () {
    final answer = SignedIn.fromJson({
      'tokens': _tokens.toJson(),
      'accountState': 'Dreaming',
    });

    expect(answer.accountState, AccountState.unknown);
    expect(answer.accountState.toJson, throwsStateError);
  });

  test('an unknown property is ignored', () {
    final answer = DriverProfile.fromJson({
      'name': 'سامر',
      'language': 'ar',
      'stars': 5,
    });

    expect(answer.toJson(), {'name': 'سامر', 'language': 'ar'});
  });

  test('a missing required property fails, and names its place only', () {
    final json = {
      'tokens': _tokens.toJson()..remove('refreshToken'),
      'accountState': 'Active',
    };

    expect(
      () => SignedIn.fromJson(json),
      throwsA(
        isA<JsonMismatch>().having(
          (error) => '$error',
          'text',
          'JsonMismatch at SignedIn.tokens.refreshToken',
        ),
      ),
    );
  });

  test('a value of another type fails', () {
    for (final json in <Object?>[
      null,
      <Object?>[],
      {'codeEndsInSeconds': '120', 'newCodeInSeconds': 0},
    ]) {
      expect(() => CodeSent.fromJson(json), throwsA(isA<JsonMismatch>()));
    }
  });

  test('a required property may be null when the description says so', () {
    final json = {
      'name': null,
      'language': 'en',
      'accountState': 'Registering',
    };

    expect(RiderProfile.fromJson(json).name, isNull);
    expect(
      () => RiderProfile.fromJson(json..remove('name')),
      throwsA(isA<JsonMismatch>()),
    );
  });

  test('a body leaves out what stays as it is', () {
    expect(const ChangeRiderProfileBody(language: Language.en).toJson(), {
      'language': 'en',
    });
  });

  test('an amount stays the text that the server wrote', () {
    const answer = {
      'distanceMetres': 10000,
      'durationSeconds': 960,
      'line': '',
      'endsAt': '2027-03-01T21:09:30.654321Z',
      'items': [
        {
          'id': 'e',
          'serviceTypeId': 's',
          'name': 'x',
          'capacity': 4,
          'fare': {'amount': '9999999999999999.10', 'currency': 'SYP'},
        },
      ],
    };

    final fare = FareEstimates.fromJson(answer).items.single.fare;

    expect((fare.amount, fare.currency), ('9999999999999999.10', 'SYP'));
  });

  test('an event of the channel has the state that a trip is read with', () {
    final heard = Realtime.events[('TripStatusChanged', 1)]!({
      'state': 'InProgress',
    }, 'data');

    expect(heard, isA<TripStatusChanged>());
    expect((heard as TripStatusChanged).state, TripState.inProgress);
  });

  test('no type writes a token or a code into a text', () {
    const body = VerifyCodeBody(phone: 'p7', code: 'c7', deviceId: 'd7');
    const start = StartTripBody(code: 'c7');
    const push = PushTokenBody(service: PushServiceName.fcm, token: 't7');

    expect(
      '$_tokens $body $start $push',
      isNot(matches(RegExp('p7|c7|d7|t7|accessToken'))),
    );
  });
}

/// The operations of `api/openapi.v1.json` with their method and path.
Map<String, String> _described() {
  final description = jsonDecode(
    File('../../api/openapi.v1.json').readAsStringSync(),
  ) as Map<String, Object?>;
  return {
    for (final MapEntry(key: path, value: item)
        in (description['paths']! as Map<String, Object?>).entries)
      for (final MapEntry(key: method, value: operation)
          in (item! as Map<String, Object?>).entries)
        (operation! as Map<String, Object?>)['operationId']! as String:
            '${method.toUpperCase()} $path',
  };
}

final class _Noted implements Exception {}

/// Writes down which operation a method sends, and answers nothing.
final class _Notes implements ApiSender {
  _Notes(this.sent, [this.bodies]);

  final Map<String, String> sent;
  final List<Object?>? bodies;

  @override
  Future<T> send<T>(
    ApiOperation operation,
    T Function(Object? json) read, {
    Map<String, Object>? path,
    Map<String, Object?>? query,
    Map<String, String>? headers,
    Object? body,
  }) async {
    sent[operation.id] = '${operation.method} ${operation.path}';
    bodies?.add(body);
    throw _Noted();
  }
}
