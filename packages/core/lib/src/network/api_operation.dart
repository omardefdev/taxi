/// One operation of the interface. `tools/client.py` writes the list of them.
final class ApiOperation {
  const ApiOperation(
    this.id,
    this.method,
    this.path, {
    required this.needsSession,
  });

  /// The `operationId` of the description.
  final String id;

  final String method;

  /// With the prefix `/api/v1`, and with the names of its parameters in braces.
  final String path;

  /// Whether the request carries the access token.
  final bool needsSession;

  @override
  String toString() => id;
}

/// What the generated client needs from the base: it sends a request, and reads the answer of a
/// success with [read]. Every failure is an `ApiFailure`.
abstract interface class ApiSender {
  Future<T> send<T>(
    ApiOperation operation,
    T Function(Object? json) read, {
    Map<String, Object> path,
    Map<String, Object?> query,
    Map<String, String> headers,
    Object? body,
  });
}
