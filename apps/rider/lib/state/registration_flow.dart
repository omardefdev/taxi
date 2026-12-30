import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_ui/taxi_ui.dart';

/// How far the registration of a rider is.
final class Registration {
  const Registration({required this.hasName, required this.documents});

  final bool hasName;
  final List<DocumentConsent> documents;

  /// The first document that is not accepted yet.
  DocumentType? get missingDocument =>
      documents.where((document) => !document.isAccepted).firstOrNull?.type;

  bool get isComplete => hasName && missingDocument == null;
}

/// What the server knows of the registration, so that it goes on at the step that is missing, also on
/// another phone. The session follows every answer, and it leaves the registration after the last one.
final registrationProvider =
    AsyncNotifierProvider.autoDispose<RegistrationFlow, Registration>(
      RegistrationFlow.new,
    );

final class RegistrationFlow extends AsyncNotifier<Registration> {
  Account get _account => ref.read(coreProvider).account;

  @override
  Future<Registration> build() async {
    final account = _account;
    final profile = await account.readProfile();
    return Registration(
      hasName: profile.name != null,
      documents: await account.readConsents(),
    );
  }

  Future<void> giveName(String name) async {
    await _account.register(name);
    _show((before) => (true, before.documents));
  }

  Future<void> accept(DocumentInForce shown) async {
    final documents = await _account.accept(shown);
    _show((before) => (before.hasName, documents));
  }

  void _show((bool, List<DocumentConsent>) Function(Registration before) next) {
    if (!ref.mounted) {
      return;
    }
    final (hasName, documents) = next(state.requireValue);
    final after = Registration(hasName: hasName, documents: documents);
    state = AsyncData(after);
    if (after.isComplete) {
      // The server misses something that this phone did not hear of.
      if (ref.read(coreProvider).session.value case OpenSession(
        isRegistering: true,
      )) {
        ref.invalidateSelf();
      }
    }
  }
}
