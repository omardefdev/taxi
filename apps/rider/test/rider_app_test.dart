import 'package:flutter/widgets.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:taxi_rider/rider_app.dart';

void main() {
  testWidgets('the root widget shows the kind of the app, from right to left', (
    tester,
  ) async {
    await tester.pumpWidget(const RiderApp());

    final text = find.text('rider');
    expect(text, findsOneWidget);
    expect(Directionality.of(tester.element(text)), TextDirection.rtl);
  });
}
