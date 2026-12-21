import 'package:dio/dio.dart';
import 'package:onlyshrooms/core/event_id.dart';

class ApiException implements Exception {
  const ApiException(
    this.message, {
    this.eventId,
    this.statusCode,
    this.cause,
  });

  final String message;
  final String? eventId;
  final int? statusCode;
  final Object? cause;

  factory ApiException.fromDio(DioException error, String fallback) {
    return ApiException(
      _message(error, fallback),
      eventId: eventIdFromDio(error),
      statusCode: error.response?.statusCode,
      cause: error,
    );
  }

  static String? eventIdFromDio(DioException error) {
    final extra = error.requestOptions.extra['eventId'];
    if (extra is String && isEventId(extra)) return extra.toUpperCase();

    final header = error.response?.headers.value('x-event-id');
    if (isEventId(header)) return header!.toUpperCase();

    final data = error.response?.data;
    if (data is Map) {
      final fromBody = data['eventId'] ?? data['EventId'];
      if (fromBody is String && isEventId(fromBody)) {
        return fromBody.toUpperCase();
      }
    }
    return null;
  }

  static String _message(DioException error, String fallback) {
    final status = error.response?.statusCode;
    if (status != null && status >= 500) return fallback;

    final data = error.response?.data;
    if (data is Map) {
      final message = data['message'] ?? data['detail'] ?? data['title'];
      if (message is String && message.trim().isNotEmpty) return message.trim();
    }
    return fallback;
  }

  @override
  String toString() => message;
}
