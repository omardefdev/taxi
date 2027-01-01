import 'package:material_ui/material_ui.dart';

/// The look of both apps: its colours, its type and its shapes. It is neutral until the company
/// delivers its brand (Q-43), and the brand then replaces this file. Nothing outside this folder
/// names a colour or a text style (APP-4).
abstract final class TaxiTheme {
  static final ThemeData light = _build();

  static const _family = 'packages/taxi_ui/IBMPlexSansArabic';

  /// The only weights of the bundled font.
  static const _normal = FontWeight.w400;
  static const _strong = FontWeight.w600;

  static final _shape = RoundedRectangleBorder(
    borderRadius: BorderRadius.circular(Sizes.corner),
  );

  static ThemeData _build() {
    final colors = ColorScheme.fromSeed(seedColor: const Color(0xFF35566F));
    final texts = _texts(colors);
    const button = Size(Sizes.touch, Sizes.touch);
    const inside = EdgeInsetsDirectional.symmetric(
      horizontal: Gaps.medium,
      vertical: Gaps.small,
    );
    return ThemeData(
      colorScheme: colors,
      fontFamily: _family,
      textTheme: texts,
      scaffoldBackgroundColor: colors.surface,
      materialTapTargetSize: MaterialTapTargetSize.padded,
      appBarTheme: AppBarThemeData(
        backgroundColor: colors.surface,
        scrolledUnderElevation: 0,
        centerTitle: false,
        titleSpacing: Gaps.large,
        actionsPadding: const EdgeInsetsDirectional.only(end: Gaps.small),
        titleTextStyle: texts.titleMedium,
      ),
      filledButtonTheme: FilledButtonThemeData(
        style: FilledButton.styleFrom(
          minimumSize: button,
          padding: inside,
          shape: _shape,
          textStyle: texts.labelLarge,
        ),
      ),
      outlinedButtonTheme: OutlinedButtonThemeData(
        style: OutlinedButton.styleFrom(
          minimumSize: button,
          padding: inside,
          shape: _shape,
          textStyle: texts.labelLarge,
        ),
      ),
      textButtonTheme: TextButtonThemeData(
        style: TextButton.styleFrom(
          minimumSize: button,
          padding: inside,
          shape: _shape,
          textStyle: texts.labelLarge,
        ),
      ),
      inputDecorationTheme: InputDecorationThemeData(
        border: OutlineInputBorder(
          borderRadius: BorderRadius.circular(Sizes.corner),
        ),
        errorMaxLines: 4,
        helperMaxLines: 4,
      ),
      listTileTheme: ListTileThemeData(shape: _shape),
    );
  }

  /// Arabic letters need more height than Latin ones, so every style says its own.
  static TextTheme _texts(ColorScheme colors) {
    TextStyle style(double size, double height, FontWeight weight) => TextStyle(
      fontFamily: _family,
      fontSize: size,
      height: height,
      fontWeight: weight,
      letterSpacing: 0,
      color: colors.onSurface,
    );
    return TextTheme(
      // A code that one person reads to another one.
      displaySmall: style(34, 1.3, _strong).copyWith(letterSpacing: 4),
      headlineMedium: style(26, 1.4, _strong),
      headlineSmall: style(22, 1.4, _strong),
      titleLarge: style(20, 1.4, _strong),
      titleMedium: style(16, 1.5, _strong),
      titleSmall: style(14, 1.5, _strong),
      bodyLarge: style(16, 1.6, _normal),
      bodyMedium: style(14, 1.6, _normal),
      bodySmall: style(13, 1.5, _normal),
      labelLarge: style(16, 1.4, _strong),
      labelMedium: style(13, 1.4, _strong),
      labelSmall: style(12, 1.4, _strong),
    );
  }
}

/// The distances between the parts of a screen.
abstract final class Gaps {
  static const double tiny = 4;
  static const double small = 8;
  static const double medium = 16;
  static const double large = 24;
  static const double huge = 40;
}

/// The sizes that every screen shares.
abstract final class Sizes {
  /// The least height and width of everything that is touched.
  static const double touch = 52;
  static const double corner = 12;
  static const double icon = 24;

  /// The dot of a colour beside its name.
  static const double dot = 16;

  /// A wide screen does not stretch a form.
  static const double form = 440;
}
