import 'package:flutter_test/flutter_test.dart';
import 'package:taxi_core/taxi_core.dart';

Matcher _fails(ServerAddressProblem problem) => throwsA(problem);

void main() {
  test(
    'a debug build without an address uses the computer of the developer',
    () {
      final address = ServerAddress.read('', isDebug: true);

      expect(address.of('/api/v1/x'), 'http://10.0.2.2:5135/api/v1/x');
      // The tests are a debug build without the value.
      expect(ServerAddress.ofBuild().of('/x'), address.of('/x'));
    },
  );

  test('a release build needs an address with TLS', () {
    expect(
      () => ServerAddress.read('', isDebug: false),
      _fails(ServerAddressProblem.missing),
    );
    expect(
      () => ServerAddress.read('http://taxi.test', isDebug: false),
      _fails(ServerAddressProblem.notSecure),
    );
    expect(
      ServerAddress.read('https://taxi.test/', isDebug: false).of('/x'),
      'https://taxi.test/x',
    );
  });

  test(
    'a release build takes an address of IPv4 with a port, over TLS alone',
    () {
      expect(
        ServerAddress.read('https://203.0.113.7:8443', isDebug: false).of('/x'),
        'https://203.0.113.7:8443/x',
      );
      expect(
        () => ServerAddress.read('http://203.0.113.7:8443', isDebug: false),
        _fails(ServerAddressProblem.notSecure),
      );
    },
  );

  test('a debug build may speak without TLS', () {
    expect(
      ServerAddress.read('http://192.168.1.4:5135', isDebug: true).of('/x'),
      'http://192.168.1.4:5135/x',
    );
  });

  test('another text is no address in any build', () {
    for (final text in [
      'taxi.test',
      'ftp://taxi.test',
      'https://',
      'https://taxi.test?x=1',
      'https://user@taxi.test',
    ]) {
      for (final isDebug in [true, false]) {
        expect(
          () => ServerAddress.read(text, isDebug: isDebug),
          _fails(ServerAddressProblem.malformed),
          reason: text,
        );
      }
    }
  });
}
