import 'dart:async';

import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_ui/taxi_ui.dart';

/// The search of one screen. Its text and its results go with the screen.
final placeSearchProvider =
    NotifierProvider.autoDispose<PlaceSearch, SearchState>(PlaceSearch.new);

final class SearchState {
  const SearchState({this.isAsking = false, this.found, this.failure});

  /// Whether an answer to the newest text is still to come.
  final bool isAsking;

  /// The newest answer. It stays until the next one comes.
  final PlacesFound? found;
  final ApiFailure? failure;

  /// Whether the text is too short for a question.
  bool get isEmpty => !isAsking && found == null && failure == null;
}

/// Finds places while a person types (PLAN-23 section 3.11): one question after a pause, and the answer to the
/// newest text alone.
final class PlaceSearch extends Notifier<SearchState> {
  static const pause = Duration(milliseconds: 300);

  Timer? _pause;
  int _question = 0;
  String _text = '';
  GeoPoint? Function() _position = _nowhere;

  static GeoPoint? _nowhere() => null;

  @override
  SearchState build() {
    ref
      ..onDispose(() => _pause?.cancel())
      // The names have the language of their question.
      ..listen(languageProvider, (_, _) => again());
    return const SearchState();
  }

  /// The person typed [text]. [position] says where he is, at the moment of the question.
  void type(String text, GeoPoint? Function() position) {
    _position = position;
    final words = text.trim();
    if (words == _text) {
      return;
    }
    _text = words;
    _pause?.cancel();
    // An answer that is on its way belongs to an older text.
    _question++;
    if (_isTooShort) {
      state = const SearchState();
      return;
    }
    state = SearchState(isAsking: true, found: state.found);
    _pause = Timer(pause, _ask);
  }

  /// Asks the same once more, at once.
  void again() {
    if (!_isTooShort) {
      _pause?.cancel();
      state = SearchState(isAsking: true, found: state.found);
      _ask().ignore();
    }
  }

  bool get _isTooShort =>
      _text.runes.length <
      ref.read(settingsProvider).of(Settings.searchMinLetters);

  Future<void> _ask() async {
    final question = ++_question;
    final position = _position();
    SearchState next;
    try {
      next = SearchState(
        found: await ref
            .read(coreProvider)
            .client
            .searchPlaces(q: _text, lat: position?.lat, lng: position?.lng),
      );
    } on ApiFailure catch (failure) {
      next = SearchState(failure: failure);
    }
    if (ref.mounted && question == _question) {
      state = next;
    }
  }
}
