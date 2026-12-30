import 'dart:async';

import 'package:taxi_core/src/account/phone_number.dart';
import 'package:taxi_core/src/app_kind.dart';
import 'package:taxi_core/src/client/taxi_client.dart';
import 'package:taxi_core/src/language/app_language.dart';
import 'package:taxi_core/src/language/language_choice.dart';
import 'package:taxi_core/src/network/api_failure.dart';
import 'package:taxi_core/src/session/device_identifier.dart';
import 'package:taxi_core/src/session/session.dart';
import 'package:taxi_core/src/session/session_state.dart';

/// What the home of an app shows of its account. The phone never stores it.
final class AccountProfile {
  const AccountProfile({required this.name});

  /// Null while a rider has not finished the registration.
  final String? name;
}

/// The account of the person who uses the app: the sign-in, the registration, the profile and its
/// language. A rider and a driver have different paths for the same things, and this class hides it.
final class Account {
  Account(this._app, this._client, this._session, this._device, this._language);

  final AppKind _app;
  final TaxiClient _client;
  final Session _session;
  final DeviceIdentifier _device;
  final LanguageChoice _language;
  Future<void>? _sending;
  Future<void>? _signingOut;

  /// Runs before the person is signed out, while the tokens are still there. It never fails, and it
  /// ends after a few seconds at most. The sending of the location sends its last batch there.
  Future<void> Function()? beforeSignOut;

  /// Asks for a verification code by SMS.
  Future<CodeSent> requestCode(PhoneNumber phone) =>
      _client.requestCode(RequestCodeBody(phone: phone.e164));

  /// Signs in with the code of the SMS.
  Future<void> verifyCode(PhoneNumber phone, String code) async =>
      _session.open(
        await _client.verifyCode(
          VerifyCodeBody(
            phone: phone.e164,
            code: code,
            deviceId: await _device.get(),
          ),
        ),
      );

  /// Gives a new rider the name. The account is active when both documents are accepted too.
  Future<void> register(String name) async {
    final profile = await _client.registerRider(RegisterRiderBody(name: name));
    await _session.setAccountState(profile.accountState);
  }

  /// The version of a document that is in force, in the language of the app.
  Future<DocumentInForce> readDocument(DocumentType type) =>
      _client.getDocument(
        type: switch (type) {
          DocumentType.terms => 'terms',
          DocumentType.privacyPolicy => 'privacy-policy',
          DocumentType.unknown => throw ArgumentError.value(type, 'type'),
        },
      );

  /// What the rider has accepted of what is in force.
  Future<List<DocumentConsent>> readConsents() async =>
      _takeConsents(await _client.getRiderConsents());

  /// Accepts the version that was on the screen. The last missing acceptance makes the account active.
  Future<List<DocumentConsent>> accept(DocumentInForce shown) async =>
      _takeConsents(
        await _client.acceptDocument(
          AcceptDocumentBody(type: shown.type, number: shown.number),
        ),
      );

  Future<List<DocumentConsent>> _takeConsents(RiderConsents answer) async {
    await _session.setAccountState(answer.accountState);
    return answer.documents;
  }

  /// Changes the name of a rider.
  Future<AccountProfile> changeName(String name) async {
    final (profile, _) = await _ofRider(
      await _client.changeRiderProfile(ChangeRiderProfileBody(name: name)),
    );
    return profile;
  }

  /// Asks for a deletion code by SMS. With a session it goes to the number of the account. Without
  /// one, because staff blocked the account, the person types the number.
  Future<CodeSent> requestDeletionCode({PhoneNumber? phone}) => phone == null
      ? _client.requestDeletionCode()
      : _client.requestDeletionCodeOfNumber(
          RequestDeletionCodeBody(phone: phone.e164),
        );

  /// Deletes the account of a rider with the code of the SMS. There is no way back.
  Future<void> deleteAccount(String code, {PhoneNumber? phone}) async {
    await (phone == null
        ? _client.deleteAccount(DeleteAccountBody(code: code))
        : _client.deleteAccountOfNumber(
            DeleteAccountOfNumberBody(phone: phone.e164, code: code),
          ));
    await _language.forgetNotSent();
    await _session.endWithAccount();
  }

  /// Reads the profile, and with it the state and the language of the account. A choice of the
  /// language that the account does not know yet is sent, and the answer is the same profile.
  Future<AccountProfile> readProfile() async {
    final choices = _language.choices;
    if (_language.isNotSent) {
      return _sendLanguage(_language.current.value);
    }
    final (profile, language) = await _read();
    if (_language.choices == choices) {
      await _take(language);
    }
    return profile;
  }

  /// Somebody chose the language. It shows at once, and the account learns of it when somebody is
  /// signed in. Without a connection it learns of it later.
  Future<void> chooseLanguage(AppLanguage language) async {
    await _language.choose(language);
    await sendLanguage();
  }

  /// Sends a choice that the account does not know yet.
  Future<void> sendLanguage() =>
      _sending ??= _sendChoices().whenComplete(() => _sending = null);

  /// A second tap waits for the first one.
  Future<void> signOut() =>
      _signingOut ??= _signOut().whenComplete(() => _signingOut = null);

  Future<void> _signOut() async {
    await beforeSignOut?.call();
    await _language.forgetNotSent();
    await _session.signOut();
  }

  Future<void> _sendChoices() async {
    try {
      while (_language.isNotSent && _session.state.value is OpenSession) {
        await _sendLanguage(_language.current.value);
      }
    } on ApiFailure {
      // The choice stays marked, and the next reading of the profile sends it.
    }
  }

  Future<AccountProfile> _sendLanguage(AppLanguage language) async {
    final (profile, _) = await _change(language);
    await _language.markSent(language);
    return profile;
  }

  Future<void> _take(Language language) async {
    if (AppLanguage.of(language) case final known?) {
      await _language.takeFromAccount(known);
    }
  }

  Future<(AccountProfile, Language)> _read() async => switch (_app) {
    AppKind.rider => _ofRider(await _client.getRiderProfile()),
    AppKind.driver => _ofDriver(await _client.getDriverProfile()),
  };

  Future<(AccountProfile, Language)> _change(AppLanguage language) async =>
      switch (_app) {
        AppKind.rider => _ofRider(
          await _client.changeRiderProfile(
            ChangeRiderProfileBody(language: language.inInterface),
          ),
        ),
        AppKind.driver => _ofDriver(
          await _client.changeDriverProfile(
            ChangeDriverProfileBody(language: language.inInterface),
          ),
        ),
      };

  Future<(AccountProfile, Language)> _ofRider(RiderProfile profile) async {
    await _session.setAccountState(profile.accountState);
    return (AccountProfile(name: profile.name), profile.language);
  }

  static Future<(AccountProfile, Language)> _ofDriver(
    DriverProfile profile,
  ) async => (AccountProfile(name: profile.name), profile.language);
}
