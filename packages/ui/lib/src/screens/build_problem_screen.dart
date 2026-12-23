import 'package:material_ui/material_ui.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_ui/src/components/screen_frame.dart';
import 'package:taxi_ui/src/l10n/generated/texts.dart';
import 'package:taxi_ui/src/language/direction_of_text.dart';
import 'package:taxi_ui/src/theme/taxi_theme.dart';

/// All that a build shows that has no address to speak to (PLAN-07 section 3.2). Only its builder can
/// help, so it stays in the first language.
class BuildProblemApp extends StatelessWidget {
  const BuildProblemApp(this.problem, {this.language, super.key});

  final ServerAddressProblem problem;
  final AppLanguage? language;

  @override
  Widget build(BuildContext context) => MaterialApp(
    debugShowCheckedModeBanner: false,
    theme: TaxiTheme.light,
    locale: Locale((language ?? AppLanguage.values.first).code),
    supportedLocales: Texts.supportedLocales,
    localizationsDelegates: Texts.localizationsDelegates,
    home: Builder(
      builder: (context) {
        final texts = Texts.of(context);
        final value = DirectionOfText.leftToRight(ServerAddress.buildValue);
        return Scaffold(
          body: ScreenBody(
            title: texts.notSetUp,
            children: [
              Text(switch (problem) {
                ServerAddressProblem.missing => texts.addressMissing(value),
                ServerAddressProblem.notSecure => texts.addressNotSecure(
                  value,
                  DirectionOfText.leftToRight('https://'),
                ),
                ServerAddressProblem.malformed => texts.addressMalformed(value),
              }),
            ],
          ),
        );
      },
    ),
  );
}
