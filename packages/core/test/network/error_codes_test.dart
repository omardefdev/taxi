import 'dart:io';

import 'package:flutter_test/flutter_test.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_core/testing.dart';

void main() {
  test('every code of the apps is in the table of the conventions', () {
    final table = {
      for (final row
          in RegExp(
            r'^\| \d{3} \| `([a-z_.]+)` \|',
            multiLine: true,
          ).allMatches(
            File('../../docs/spec/02-conventions.md').readAsStringSync(),
          ))
        row.group(1)!,
    };

    expect(table, hasLength(greaterThan(30)));
    expect(ErrorCodes.all.toSet().difference(table), isEmpty);
  });

  test('the played server says the words of the real one', () {
    final sources = [
      '../../src/Taxi.Shared/Errors/CommonErrors.cs',
      '../../src/Taxi.Modules.Identity/Application/IdentityErrors.cs',
      '../../src/Taxi.Modules.Catalog/Application/CatalogErrors.cs',
      '../../src/Taxi.Modules.Trips/Domain/TripErrors.cs',
    ].map((path) => File(path).readAsStringSync()).join();
    final real = {
      for (final match in RegExp(
        r'new\(\s*"([a-z_.]+)",\s*(\d{3}),'
        r'\s*new\("([^"]*)", "([^"]*)"\),\s*new\("([^"]*)", "([^"]*)"\)\)',
      ).allMatches(sources))
        match.group(1)!: [for (var i = 2; i <= 6; i++) match.group(i)],
    };

    expect(playedTexts.keys, containsAll(ErrorCodes.all));
    for (final MapEntry(key: code, value: text) in playedTexts.entries) {
      expect(real[code], [
        '${text.status}',
        text.title.$1,
        text.title.$2,
        text.detail.$1,
        text.detail.$2,
      ], reason: code);
    }
  });
}
