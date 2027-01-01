import 'package:clock/clock.dart';
import 'package:material_ui/material_ui.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_ui/src/components/countdown.dart';
import 'package:taxi_ui/src/components/help_button.dart';
import 'package:taxi_ui/src/components/notice.dart';
import 'package:taxi_ui/src/l10n/generated/texts.dart';
import 'package:taxi_ui/src/language/time_text.dart';

/// Says why a request brought no result, in the words of the server when it gave some (PLAN-07
/// section 3.5). With [onTryAgain] it has the button for it.
class FailureNotice extends StatefulWidget {
  const FailureNotice(
    this.failure, {
    this.onTryAgain,
    this.until,
    this.hasHelp = true,
    super.key,
  });

  /// An `ApiFailure`, or whatever else went wrong.
  final Object failure;
  final VoidCallback? onTryAgain;

  /// When the pause of the server ends, by the clock of the phone. Null counts it from the moment at which the
  /// notice appears. Who keeps the failure for longer than one notice says it.
  final DateTime? until;

  /// Whether it may offer the help. A screen that has the button already says no.
  final bool hasHelp;

  @override
  State<FailureNotice> createState() => _FailureNoticeState();
}

class _FailureNoticeState extends State<FailureNotice> {
  late DateTime _tryAgainAt = _pauseEnds();

  @override
  void didUpdateWidget(FailureNotice before) {
    super.didUpdateWidget(before);
    if (!identical(before.failure, widget.failure) ||
        before.until != widget.until) {
      _tryAgainAt = _pauseEnds();
    }
  }

  DateTime _pauseEnds() =>
      widget.until ??
      clock.now().add(switch (widget.failure) {
        Refusal(:final retryAfter?) => retryAfter,
        _ => Duration.zero,
      });

  @override
  Widget build(BuildContext context) {
    final texts = Texts.of(context);
    final isUnknown = switch (widget.failure) {
      Refusal(:final code) => !ErrorCodes.all.contains(code),
      _ => false,
    };
    return Countdown(
      until: _tryAgainAt,
      builder: (context, pause) {
        final below = [
          if (pause > Duration.zero)
            Text(texts.tryAgainIn(timeText(pause)))
          else if (widget.onTryAgain case final tryAgain?)
            OutlinedButton(onPressed: tryAgain, child: Text(texts.tryAgain)),
        ];
        return switch (widget.failure) {
          NoAnswer() => Notice(
            title: texts.noConnection,
            text: texts.noConnectionText,
            icon: Icons.wifi_off,
            isProblem: true,
            children: below,
          ),
          Refusal(:final code, :final problem) => Notice(
            title: problem.title,
            text: problem.detail,
            icon: Icons.error_outline,
            isProblem: true,
            children: [
              // The support finds a failure that the app does not know by this number.
              if (isUnknown) ...[
                Text(texts.traceNumber),
                SelectableText(
                  problem.traceId,
                  textDirection: TextDirection.ltr,
                ),
              ],
              ...below,
              if (widget.hasHelp &&
                  (isUnknown || code == ErrorCodes.driverNotRegistered))
                const HelpButton(),
            ],
          ),
          _ => Notice(
            title: texts.failure,
            text: texts.failureText,
            icon: Icons.error_outline,
            isProblem: true,
            children: below,
          ),
        };
      },
    );
  }
}
