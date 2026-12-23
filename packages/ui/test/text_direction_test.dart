import 'package:flutter/widgets.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_ui/taxi_ui.dart';

void main() {
  test('Arabic runs from right to left, English from left to right', () {
    expect(AppLanguage.values.first, AppLanguage.arabic);
    expect(AppLanguage.arabic.textDirection, TextDirection.rtl);
    expect(AppLanguage.english.textDirection, TextDirection.ltr);
  });
}
