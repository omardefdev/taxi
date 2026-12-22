import 'dart:ui' show TextDirection;

import 'package:flutter_test/flutter_test.dart';
import 'package:taxi_ui/taxi_ui.dart';

void main() {
  test('the languages are Arabic and then English', () {
    expect(AppLanguage.values.map((language) => language.code), ['ar', 'en']);
  });

  test('Arabic runs from right to left, English from left to right', () {
    expect(AppLanguage.arabic.textDirection, TextDirection.rtl);
    expect(AppLanguage.english.textDirection, TextDirection.ltr);
  });
}
