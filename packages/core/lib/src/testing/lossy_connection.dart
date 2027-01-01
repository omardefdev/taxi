import 'dart:typed_data';

import 'package:dio/dio.dart';
import 'package:dio/io.dart';
import 'package:taxi_core/src/network/api_operation.dart';

/// The real connection of a trial, which can lose an answer as a bad network does: the server has done
/// its work, and the app never hears of it.
final class LossyConnection implements HttpClientAdapter {
  final HttpClientAdapter _real = IOHttpClientAdapter();

  /// The answer to the next request of this operation gets lost. Its path has no parameter.
  ApiOperation? losesNext;

  /// The keys of all requests that had one, in their order.
  final List<String> keys = [];

  @override
  Future<ResponseBody> fetch(
    RequestOptions options,
    Stream<Uint8List>? requestStream,
    Future<void>? cancelFuture,
  ) async {
    for (final MapEntry(:key, :value) in options.headers.entries) {
      if (key.toLowerCase() == 'idempotency-key') {
        keys.add('$value');
      }
    }
    final answer = await _real.fetch(options, requestStream, cancelFuture);
    if (losesNext case ApiOperation(:final method, :final path)
        when options.method == method && options.uri.path.endsWith(path)) {
      losesNext = null;
      await answer.stream.drain<void>();
      throw DioException.receiveTimeout(
        timeout: options.receiveTimeout ?? Duration.zero,
        requestOptions: options,
      );
    }
    return answer;
  }

  @override
  void close({bool force = false}) => _real.close(force: force);
}
