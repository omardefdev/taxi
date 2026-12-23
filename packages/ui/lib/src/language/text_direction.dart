import 'package:flutter/widgets.dart';
import 'package:taxi_core/taxi_core.dart';

extension DirectionOfLanguage on AppLanguage {
  /// The direction of every screen in this language (C-01 BR-1).
  TextDirection get textDirection => switch (this) {
    AppLanguage.arabic => TextDirection.rtl,
    AppLanguage.english => TextDirection.ltr,
  };
}
