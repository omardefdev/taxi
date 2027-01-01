import 'dart:async';

import 'package:flutter/foundation.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_ui/src/state/links.dart';

/// The core of the app. `TaxiApp` puts it here.
final coreProvider = Provider<TaxiCore>((ref) => throw UnimplementedError());

final sessionProvider = _follow((core) => core.session);

final settingsProvider = _follow((core) => core.settings);

final languageProvider = _follow((core) => core.language);

/// The time of the server. Only what compares a moment of the server with now asks for it.
final serverTimeProvider = _follow((core) => core.serverTime);

/// Whether the person sees the app.
final isInFrontProvider = _follow((core) => core.isInFront);

/// What the realtime channel does now.
final channelProvider = _follow((core) => core.channel);

/// Whether the realtime channel has been lost for so long that a person should know. A short loss
/// shows nothing, because every phone has one now and then.
final isChannelLateProvider = NotifierProvider<LateChannel, bool>(
  LateChannel.new,
);

final class LateChannel extends Notifier<bool> {
  static const patience = Duration(seconds: 5);

  @override
  bool build() {
    if (ref.watch(channelProvider) == ChannelState.lost) {
      final timer = Timer(patience, () => state = true);
      ref.onDispose(timer.cancel);
    }
    return false;
  }
}

/// The profile of the account, read again each time that a screen begins to show it.
final profileProvider =
    AsyncNotifierProvider.autoDispose<ProfileOfAccount, AccountProfile>(
      ProfileOfAccount.new,
    );

final class ProfileOfAccount extends AsyncNotifier<AccountProfile> {
  @override
  Future<AccountProfile> build() =>
      ref.watch(coreProvider).account.readProfile();

  /// Changes the name of a rider, and every screen shows the new one.
  Future<void> changeName(String name) async {
    final changed = await ref.read(coreProvider).account.changeName(name);
    if (ref.mounted) {
      state = AsyncData(changed);
    }
  }
}

/// What leaves the app: the dialer and the browser.
final linksProvider = Provider<Links>((ref) => const PhoneLinks());

Provider<T> _follow<T>(ValueListenable<T> Function(TaxiCore core) of) =>
    Provider((ref) {
      final listenable = of(ref.watch(coreProvider));
      listenable.addListener(ref.invalidateSelf);
      ref.onDispose(() => listenable.removeListener(ref.invalidateSelf));
      return listenable.value;
    });
