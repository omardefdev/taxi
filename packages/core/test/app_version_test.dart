import 'package:flutter_test/flutter_test.dart';
import 'package:taxi_core/taxi_core.dart';

void main() {
  test('versions are compared by their numbers', () {
    const ascending = ['0.9.9', '1.0.0', '1.0.10', '1.2.0', '1.10.0', '2.0.0'];
    final versions = [for (final text in ascending) AppVersion.tryParse(text)!];

    expect([...versions.reversed]..sort(), versions);
    expect(versions.map((version) => '$version'), ascending);
    expect(const AppVersion(1, 2, 3), AppVersion.tryParse('1.2.3'));
  });

  test('another text is no version', () {
    for (final text in ['', '1.0', '1.0.0+4', 'v1.0.0', '1.0.x', '01.0.0']) {
      expect(AppVersion.tryParse(text), isNull, reason: text);
    }
  });
}
