import 'dart:convert';

import 'package:flutter/foundation.dart';
import 'package:taxi_core/src/client/taxi_client.dart';
import 'package:taxi_core/src/log/app_log.dart';
import 'package:taxi_core/src/network/api_base.dart';
import 'package:taxi_core/src/network/api_failure.dart';
import 'package:taxi_core/src/network/error_codes.dart';
import 'package:taxi_core/src/network/json_reader.dart';
import 'package:taxi_core/src/session/device_identifier.dart';
import 'package:taxi_core/src/session/session_state.dart';
import 'package:taxi_core/src/store/stores.dart';

/// The session of this phone: its tokens, its state, its refresh and its end (PLAN-07 section 3.4).
///
/// Nothing here shows a token to another class than the base of the network.
final class Session implements AccessTokens {
  Session(this._stores, this._device, this._base, this._client);

  final Stores _stores;
  final DeviceIdentifier _device;
  final ApiBase _base;
  final TaxiClient _client;

  final _state = ValueNotifier<SessionState>(const SignedOut());
  SessionTokens? _tokens;
  Future<String?>? _renewal;

  ValueListenable<SessionState> get state => _state;

  @override
  String? get accessToken => _tokens?.accessToken;

  /// Reads the stored session. The network is not asked: the first request finds out whether the
  /// session still lives.
  Future<void> load() async {
    _tokens = await _readTokens();
    if (_tokens != null) {
      final stored = await _stores.read(PlainKey.accountState);
      _state.value = OpenSession(
        isRegistering: stored == AccountState.registering.value,
      );
    }
  }

  /// Begins the session that a right code opened. It is stored before it is used.
  Future<void> open(SignedIn signedIn) async {
    await _writeTokens(signedIn.tokens);
    await _writeState(signedIn.accountState);
    _tokens = signedIn.tokens;
    _state.value = OpenSession.of(signedIn.accountState);
    AppLog.event(AppEvent.sessionOpened);
  }

  /// The server said how far the account is.
  Future<void> setAccountState(AccountState account) async {
    if (_state.value case OpenSession(:final isRegistering)
        when isRegistering != (account == AccountState.registering)) {
      _state.value = OpenSession.of(account);
      await _writeState(account);
    }
  }

  /// Ends the session on this phone at once, and then tells the server. Without a connection the
  /// server does not learn of it, and its session ends by itself.
  Future<void> signOut() async {
    final tokens = _tokens;
    if (tokens == null) {
      return;
    }
    AppLog.event(AppEvent.signedOut);
    await _forget(const SignedOut());
    try {
      await _endOnServer(tokens);
    } on ApiFailure {
      // The base has written the line of the request. Nobody waits for the answer.
    }
  }

  /// The account is deleted. The server ended its sessions with it, so no request goes there. The
  /// phone forgets the tokens and what it calls itself.
  Future<void> endWithAccount() async {
    AppLog.event(AppEvent.accountDeleted);
    await _forget(const SignedOut(accountDeleted: true));
    await _device.forget();
  }

  /// Back from the screen of a blocked account to the sign-in.
  void leaveBlockedAccount() {
    if (_state.value is AccountBlocked) {
      _state.value = const SignedOut();
    }
  }

  /// What a refusal of any request means for the session.
  void learnFrom(Refusal refusal) {
    switch (refusal.code) {
      case ErrorCodes.accountBlocked:
        AppLog.event(AppEvent.accountBlocked);
        _forget(
          AccountBlocked(
            title: refusal.problem.title,
            detail: refusal.problem.detail,
          ),
        ).ignore();
      case ErrorCodes.consentRequired:
        setAccountState(AccountState.registering).ignore();
    }
  }

  /// Several requests can be refused at the same moment. They share one refresh, and a request that
  /// comes late gets the tokens that are there already.
  @override
  Future<String?> renew(String refused) async {
    final tokens = _tokens;
    if (tokens == null || tokens.accessToken != refused) {
      return tokens?.accessToken;
    }
    return _renewal ??= _renew(tokens).whenComplete(() => _renewal = null);
  }

  @override
  Future<void> giveUp(String refused) async {
    if (_tokens?.accessToken == refused) {
      await _end();
    }
  }

  void close() => _state.dispose();

  Future<String?> _renew(SessionTokens old) async {
    // The store is asked first, because an old refresh token that is used again ends the session
    // (D-082).
    var tokens = await _readTokens();
    if (tokens == null || tokens.accessToken == old.accessToken) {
      try {
        tokens = await _refresh(old);
      } on Refusal catch (refusal) {
        if (refusal.code
            case ErrorCodes.sessionExpired || ErrorCodes.validationFailed) {
          if (identical(_tokens, old)) {
            await _end();
          }
          return null;
        }
        rethrow;
      }
      if (identical(_tokens, old)) {
        await _writeTokens(tokens);
      }
      AppLog.event(AppEvent.sessionRefreshed);
    }
    if (identical(_tokens, old)) {
      _tokens = tokens;
    } else {
      // Somebody signed out in the meantime, so the store follows what holds now.
      await _writeTokens(_tokens);
    }
    return _tokens?.accessToken;
  }

  Future<SessionTokens> _refresh(SessionTokens old) async =>
      _client.refreshTokens(
        RefreshTokensBody(
          refreshToken: old.refreshToken,
          deviceId: await _device.get(),
        ),
      );

  Future<void> _endOnServer(SessionTokens tokens) async {
    try {
      await TaxiClient(_base.withToken(tokens.accessToken)).signOut();
    } on Refusal catch (refusal) {
      if (refusal.code == ErrorCodes.sessionExpired) {
        final last = await _refresh(tokens);
        await TaxiClient(_base.withToken(last.accessToken)).signOut();
      }
    }
  }

  Future<void> _end() {
    AppLog.event(AppEvent.sessionEnded);
    return _forget(const SignedOut(sessionEnded: true));
  }

  /// The state changes first, so that nothing uses the tokens while the store deletes them.
  Future<void> _forget(SessionState next) async {
    _tokens = null;
    _state.value = next;
    await _writeTokens(null);
    await _stores.write(PlainKey.accountState, null);
  }

  Future<SessionTokens?> _readTokens() async {
    final stored = await _stores.readSecret(SecretKey.tokens);
    if (stored == null) {
      return null;
    }
    try {
      return SessionTokens.fromJson(jsonDecode(stored));
    } on FormatException {
      return _notReadable();
    } on JsonMismatch {
      return _notReadable();
    }
  }

  static SessionTokens? _notReadable() {
    AppLog.event(AppEvent.secureStoreNotReadable);
    return null;
  }

  /// Both tokens are one entry, so they are never stored by halves.
  Future<void> _writeTokens(SessionTokens? tokens) => _stores.writeSecret(
    SecretKey.tokens,
    tokens == null ? null : jsonEncode(tokens.toJson()),
  );

  Future<void> _writeState(AccountState account) => _stores.write(
    PlainKey.accountState,
    account == AccountState.registering
        ? account.value
        : AccountState.active.value,
  );
}
