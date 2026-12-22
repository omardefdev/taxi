import 'package:flutter_test/flutter_test.dart';
import 'package:taxi_core/taxi_core.dart';

void main() {
  test('each app has its value of the header X-App', () {
    expect(AppKind.headerName, 'X-App');
    expect(
      {for (final kind in AppKind.values) kind: kind.headerValue},
      {AppKind.rider: 'rider', AppKind.driver: 'driver'},
    );
  });
}
