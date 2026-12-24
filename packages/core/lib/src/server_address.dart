import 'package:flutter/foundation.dart';

/// Where the server is. The build says it, and never the code or an answer of the server:
/// `flutter build apk --dart-define=TAXI_SERVER_URL=https://…`.
final class ServerAddress {
  const ServerAddress._(this._base);

  /// The name of the build value.
  static const buildValue = 'TAXI_SERVER_URL';

  /// The computer of the developer, as the emulator of Android sees it, with the port of
  /// `dotnet run --project src/Taxi.Host`.
  static const ofDeveloper = 'http://10.0.2.2:5135';

  /// The address of this build, or a [ServerAddressProblem].
  static ServerAddress ofBuild() => read(
    // ignore: avoid_redundant_argument_values, the name stands here for the reader
    const String.fromEnvironment(buildValue, defaultValue: ''),
    isDebug: kDebugMode,
  );

  /// Reads a build value. Only a debug build may leave it out or speak without TLS.
  static ServerAddress read(String value, {required bool isDebug}) {
    final text = value.trim();
    if (text.isEmpty) {
      return isDebug
          ? const ServerAddress._(ofDeveloper)
          : throw ServerAddressProblem.missing;
    }
    return ServerAddress._(wholeAddress(text, isDebug: isDebug));
  }

  final String _base;

  /// The whole address of a path of the interface.
  String of(String path) => '$_base$path';
}

/// The address without a slash at its end, when it is whole: `http` or `https`, a host, no user, no
/// query and no fragment. Only a debug build takes one without TLS. Throws a [ServerAddressProblem].
String wholeAddress(String text, {required bool isDebug}) {
  final uri = Uri.tryParse(text);
  if (uri == null ||
      uri.host.isEmpty ||
      uri.userInfo.isNotEmpty ||
      uri.hasQuery ||
      uri.hasFragment ||
      !(uri.isScheme('https') || uri.isScheme('http'))) {
    throw ServerAddressProblem.malformed;
  }
  if (!uri.isScheme('https') && !isDebug) {
    throw ServerAddressProblem.notSecure;
  }
  return text.endsWith('/') ? text.substring(0, text.length - 1) : text;
}

/// What is wrong with an address. A build with such an address of the server does not start.
enum ServerAddressProblem implements Exception {
  /// A release build without an address.
  missing,

  /// A release build whose address does not begin with `https://`.
  notSecure,

  /// No address at all.
  malformed,
}
