import 'package:material_ui/material_ui.dart';
import 'package:taxi_ui/src/components/notice.dart';
import 'package:taxi_ui/src/l10n/generated/texts.dart';

/// Says that the realtime channel is lost and that live data is late. A screen with live data shows it
/// while `isChannelLateProvider` says so, and nobody has to do anything about it.
class ConnectionNotice extends StatelessWidget {
  const ConnectionNotice({super.key});

  @override
  Widget build(BuildContext context) {
    final texts = Texts.of(context);
    return Notice(
      title: texts.connectionLost,
      text: '${texts.reconnecting}\n${texts.dataIsLate}',
      icon: Icons.sync_problem,
    );
  }
}
