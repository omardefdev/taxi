import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:material_ui/material_ui.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_rider/components/trip_words.dart';
import 'package:taxi_rider/state/open_trip.dart';
import 'package:taxi_ui/taxi_ui.dart';

/// Asks the rider why, before the trip that the app follows is cancelled.
Future<void> showCancellation(BuildContext context) => Navigator.of(context)
    .push(MaterialPageRoute<void>(builder: (_) => const CancellationScreen()));

/// «إلغاء الرحلة» (S-R-10, PLAN-25 section 3.10): one reason, chosen by the rider. The trip stays what it is until the
/// server has said yes.
class CancellationScreen extends ConsumerStatefulWidget {
  const CancellationScreen({super.key});

  @override
  ConsumerState<CancellationScreen> createState() => _CancellationScreenState();
}

class _CancellationScreenState extends ConsumerState<CancellationScreen>
    with Sending {
  /// The trip stays on the screen while the screen goes away.
  late TripAnswer? _trip = ref.read(openTripProvider).trip;
  final _text = TextEditingController();
  CancellationReason? _reason;

  @override
  void dispose() {
    _text.dispose();
    super.dispose();
  }

  /// In the search no driver is there who could be late or ask for anything.
  List<CancellationReason> _reasonsOf(TripAnswer trip) => [
    CancellationReason.riderChangedMind,
    if (!trip.isSearching) CancellationReason.riderDriverLate,
    CancellationReason.riderWrongAddress,
    if (!trip.isSearching) CancellationReason.riderDriverAsked,
    CancellationReason.riderOther,
  ];

  void _onTrip(TripAnswer? trip) {
    if (trip == null) {
      // The trip is cancelled. The home has its points as they were.
      context.go(Places.home);
      return;
    }
    setState(() {
      _trip = trip;
      if (!_reasonsOf(trip).contains(_reason)) {
        _reason = null;
      }
    });
  }

  bool get _isComplete =>
      _reason != null &&
      (_reason != CancellationReason.riderOther ||
          _text.text.trim().isNotEmpty);

  Future<void> _send() => send(
    () => ref
        .read(openTripProvider.notifier)
        .cancel(
          _reason!,
          text: _reason == CancellationReason.riderOther
              ? _text.text.trim()
              : null,
        ),
  );

  @override
  Widget build(BuildContext context) {
    final texts = Texts.of(context);
    forgetFailureWithLanguage();
    ref.listen(
      openTripProvider.select((followed) => followed.trip),
      (_, trip) => _onTrip(trip),
    );
    final trip = _trip;
    return ScreenFrame(
      title: texts.cancelTrip,
      children: trip == null || !trip.canBeCancelled
          ? _tooLate(texts, trip)
          : _form(texts, trip),
    );
  }

  /// The trip went on or ended, here or while the cancellation was on its way.
  List<Widget> _tooLate(Texts texts, TripAnswer? trip) => [
    if (trip != null)
      trip.state == TripState.cancelled
          ? Notice(title: stateText(texts, trip))
          : Notice(
              title: texts.cancellationTooLate,
              text: stateText(texts, trip),
            ),
    MainButton(
      label: texts.showTrip,
      onPressed: () => Navigator.of(context).pop(),
    ),
  ];

  List<Widget> _form(Texts texts, TripAnswer trip) {
    final refused = switch (failure) {
      Refusal(:final problem) => problem.errors?['text']?.firstOrNull?.message,
      _ => null,
    };
    return [
      Semantics(
        header: true,
        child: Text(
          texts.cancellationReason,
          style: Theme.of(context).textTheme.titleMedium,
        ),
      ),
      RadioGroup<CancellationReason>(
        groupValue: _reason,
        onChanged: (reason) => setState(() {
          _reason = reason;
          failure = null;
        }),
        child: Column(
          children: [
            for (final reason in _reasonsOf(trip))
              RadioListTile(
                value: reason,
                enabled: !isSending,
                contentPadding: EdgeInsetsDirectional.zero,
                title: Text(_words(texts, reason)),
              ),
          ],
        ),
      ),
      if (_reason == CancellationReason.riderOther)
        TextField(
          controller: _text,
          enabled: !isSending,
          textInputAction: TextInputAction.done,
          enableIMEPersonalizedLearning: false,
          onChanged: (_) => setState(() => failure = null),
          decoration: InputDecoration(
            labelText: texts.ownReason,
            errorText: refused,
          ),
        ),
      if (failure case final failure? when refused == null)
        FailureNotice(failure),
      MainButton(
        label: texts.cancelTrip,
        isBusy: isSending,
        onPressed: _isComplete ? _send : null,
      ),
      TextButton(
        onPressed: isSending ? null : () => Navigator.of(context).pop(),
        child: Text(texts.keepTrip),
      ),
    ];
  }

  /// As `docs/spec/05-trip-lifecycle.md` calls them.
  static String _words(Texts texts, CancellationReason reason) =>
      switch (reason) {
        CancellationReason.riderChangedMind => texts.riderChangedMind,
        CancellationReason.riderDriverLate => texts.riderDriverLate,
        CancellationReason.riderWrongAddress => texts.riderWrongAddress,
        CancellationReason.riderDriverAsked => texts.riderDriverAsked,
        _ => texts.riderOther,
      };
}
