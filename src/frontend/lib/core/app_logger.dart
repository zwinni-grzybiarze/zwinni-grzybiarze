import 'dart:async';

import 'package:dio/dio.dart';
import 'package:flutter/foundation.dart';
import 'package:flutter/material.dart';
import 'package:logging/logging.dart';
import 'package:onlyshrooms/core/config.dart';
import 'package:onlyshrooms/core/event_id.dart';

class AppLog {
  AppLog._();

  static final Logger logger = Logger('onlyshrooms');
  static Dio? _dio;
  static bool _initialized = false;
  static bool _shipping = false;
  static String? lastEventId;
  static final List<Map<String, String?>> _pending = [];

  static void init() {
    if (_initialized) return;
    _initialized = true;
    Logger.root.level = Level.WARNING;
    hierarchicalLoggingEnabled = true;
    logger.onRecord.listen(_onRecord);

    FlutterError.onError = (details) {
      FlutterError.presentError(details);
      final eventId = createEventId();
      lastEventId = eventId;
      error(
        details.exceptionAsString(),
        eventId: eventId,
        error: details.exception,
        stackTrace: details.stack,
      );
    };

    PlatformDispatcher.instance.onError = (exception, stack) {
      final eventId = createEventId();
      lastEventId = eventId;
      error(
        exception.toString(),
        eventId: eventId,
        error: exception,
        stackTrace: stack,
      );
      return true;
    };

    ErrorWidget.builder = (details) {
      final eventId = lastEventId ?? createEventId();
      lastEventId = eventId;
      return _LoggedErrorWidget(eventId: eventId);
    };
  }

  static void warning(
    String message, {
    required String eventId,
    Object? error,
    StackTrace? stackTrace,
  }) {
    logger.warning(_format(message, eventId), error, stackTrace);
    _enqueue('WARNING', message, eventId, error, stackTrace);
  }

  static void error(
    String message, {
    required String eventId,
    Object? error,
    StackTrace? stackTrace,
  }) {
    logger.severe(_format(message, eventId), error, stackTrace);
    _enqueue('ERROR', message, eventId, error, stackTrace);
  }

  static String _format(String message, String eventId) => '[$eventId] $message';

  static void _onRecord(LogRecord record) {
    if (kDebugMode) {
      debugPrint('${record.level.name}: ${record.message}');
    }
  }

  static void _enqueue(
    String level,
    String message,
    String eventId,
    Object? error,
    StackTrace? stackTrace,
  ) {
    final exception = [
      if (error != null) error.toString(),
      if (stackTrace != null) stackTrace.toString(),
    ].join('\n');
    _pending.add({
      'eventId': eventId,
      'level': level,
      'message': _clip(message, 4000),
      'exception': exception.isEmpty ? null : _clip(exception, 16000),
      'logger': 'onlyshrooms',
    });
    unawaited(_flush());
  }

  static Future<void> _flush() async {
    if (_shipping || _pending.isEmpty) return;
    _shipping = true;
    final batch = List<Map<String, String?>>.from(_pending);
    _pending.clear();
    try {
      _dio ??= Dio(
        BaseOptions(
          baseUrl: AppConfig.apiBase,
          connectTimeout: const Duration(seconds: 5),
          receiveTimeout: const Duration(seconds: 5),
          headers: {'Content-Type': 'application/json'},
        ),
      );
      await _dio!.post<void>(
        '/api/logs/frontend',
        data: {'events': batch},
      );
    } catch (_) {
      // Never re-log ingest failures.
    } finally {
      _shipping = false;
      if (_pending.isNotEmpty) unawaited(_flush());
    }
  }

  static String _clip(String value, int max) =>
      value.length <= max ? value : value.substring(0, max);
}

class _LoggedErrorWidget extends StatelessWidget {
  const _LoggedErrorWidget({required this.eventId});

  final String eventId;

  @override
  Widget build(BuildContext context) {
    return ColoredBox(
      color: const Color(0xFF1B4332),
      child: Center(
        child: Text(
          'Wystąpił błąd. Kod: $eventId',
          style: const TextStyle(color: Color(0xFFF0EAD2)),
          textAlign: TextAlign.center,
        ),
      ),
    );
  }
}
