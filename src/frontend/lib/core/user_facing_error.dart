import 'package:dio/dio.dart';
import 'package:onlyshrooms/core/api_exception.dart';
import 'package:onlyshrooms/core/app_logger.dart';
import 'package:onlyshrooms/core/event_id.dart';

const unexpectedErrorMessage = 'Wystąpił błąd.';

class UserFacingError {
  const UserFacingError({required this.message, required this.eventId});

  final String message;
  final String eventId;

  String get display => '$message Kod: $eventId';
}

UserFacingError userFacingError(
  Object error, {
  StackTrace? stackTrace,
  String? prefix,
}) {
  final eventId = extractEventId(error) ?? createEventId();
  final expected = _expectedMessage(error);
  final message = expected ?? unexpectedErrorMessage;
  final text = prefix == null || prefix.isEmpty ? message : '$prefix $message';
  AppLog.warning(
    error.toString(),
    eventId: eventId,
    error: error,
    stackTrace: stackTrace,
  );
  return UserFacingError(message: text, eventId: eventId);
}

String formatUserFacingError(
  Object error, {
  StackTrace? stackTrace,
  String? prefix,
}) =>
    userFacingError(error, stackTrace: stackTrace, prefix: prefix).display;

String? extractEventId(Object error) {
  if (error is ApiException) {
    if (isEventId(error.eventId)) return error.eventId!.toUpperCase();
    if (error.cause != null) return extractEventId(error.cause!);
  }

  if (error is DioException) {
    return ApiException.eventIdFromDio(error);
  }
  return null;
}

String? _expectedMessage(Object error) {
  if (error is ApiException) {
    final status = error.statusCode;
    if (status == null || status >= 500) return null;
    final message = error.message.trim();
    return message.isEmpty ? null : message;
  }

  if (error is DioException) {
    final status = error.response?.statusCode;
    if (status == null || status >= 500) return null;
    final server = _serverMessage(error);
    if (server != null) return server;
    if (status == 401) return 'Wymagane jest zalogowanie.';
    if (status == 403) return 'Brak uprawnień.';
    if (status == 404) return 'Nie znaleziono.';
    if (status == 429) return 'Zbyt wiele prób. Odczekaj chwilę i spróbuj ponownie.';
    return null;
  }

  if (error is StateError) {
    final message = error.message.trim();
    return message.isEmpty ? null : message;
  }

  return null;
}

String? _serverMessage(DioException error) {
  final data = error.response?.data;
  if (data is Map) {
    final message = data['message'] ?? data['detail'] ?? data['title'];
    if (message is String && message.trim().isNotEmpty) return message.trim();
  }
  if (data is String && data.trim().isNotEmpty && data.length < 300) {
    return data.trim();
  }
  return null;
}
