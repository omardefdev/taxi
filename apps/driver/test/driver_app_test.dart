import 'package:flutter/widgets.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:taxi_driver/driver_app.dart';

void main() {
  testWidgets('the root widget shows the kind of the app, from right to left', (
    tester,
  ) async {
    await tester.pumpWidget(const DriverApp());

    final text = find.text('driver');
    expect(text, findsOneWidget);
    expect(Directionality.of(tester.element(text)), TextDirection.rtl);
  });
}
