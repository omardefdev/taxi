import 'package:flutter/foundation.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_ui/src/state/links.dart';

/// The core of the app. `TaxiApp` puts it here.
final coreProvider = Provider<TaxiCore>(
  (ref) => throw UnimplementedError(),
);

final sessionProvider = _follow((core) => core.session);

final settingsProvider = _follow((core) => core.settings);

final languageProvider = _follow((core) => core.language);

/// The profile of the account, read again each time that a screen begins to show it.
final profileProvider = FutureProvider.autoDispose<AccountProfile>(
  (ref) => ref.watch(coreProvider).account.readProfile(),
);

/// What leaves the app: the dialer and the browser.
final linksProvider = Provider<Links>((ref) => const PhoneLinks());

Provider<T> _follow<T>(ValueListenable<T> Function(TaxiCore core) of) =>
    Provider((ref) {
      final listenable = of(ref.watch(coreProvider));
      listenable.addListener(ref.invalidateSelf);
      ref.onDispose(() => listenable.removeListener(ref.invalidateSelf));
      return listenable.value;
    });
