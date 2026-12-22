/// The two apps of the system.
enum AppKind {
  rider('rider'),
  driver('driver');

  const AppKind(this.headerValue);

  /// The header that tells the server which app sends a request
  /// (docs/spec/02-conventions.md, section 11).
  static const String headerName = 'X-App';

  /// The value of [headerName] in every request of this app.
  final String headerValue;
}
