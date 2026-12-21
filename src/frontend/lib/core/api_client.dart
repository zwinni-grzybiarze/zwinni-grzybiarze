import 'package:flutter_secure_storage/flutter_secure_storage.dart';
import 'package:shared_preferences/shared_preferences.dart';
import 'package:dio/dio.dart';
import 'package:onlyshrooms/core/config.dart';
import 'package:onlyshrooms/core/event_id.dart';
import 'package:onlyshrooms/core/user_facing_error.dart';

Future<String?> readStoredJwt() async {
  const storage = FlutterSecureStorage();
  try {
    final secure = await storage.read(key: 'jwt');
    if (secure != null && secure.isNotEmpty) return secure;
  } catch (_) {}

  final prefs = await SharedPreferences.getInstance();
  final fromPrefs = prefs.getString('jwt');
  if (fromPrefs != null && fromPrefs.isNotEmpty) return fromPrefs;
  return null;
}

Dio createApiClient() {
  final dio = Dio(
    BaseOptions(
      baseUrl: AppConfig.apiBase,
      connectTimeout: const Duration(seconds: 10),
      receiveTimeout: const Duration(seconds: 20),
      headers: {'Content-Type': 'application/json'},
    ),
  );

  dio.interceptors.add(
    InterceptorsWrapper(
      onRequest: (options, handler) async {
        final eventId = normalizeEventId(
          options.headers['X-Event-Id'] as String? ??
              options.extra['eventId'] as String?,
        );
        options.extra['eventId'] = eventId;
        options.headers['X-Event-Id'] = eventId;

        final token = await readStoredJwt();
        if (token != null && token.isNotEmpty) {
          options.headers['Authorization'] = 'Bearer $token';
        }

        handler.next(options);
      },
      onError: (error, handler) {
        final fromResponse = extractEventId(error);
        if (fromResponse != null) {
          error.requestOptions.extra['eventId'] = fromResponse;
        }
        handler.next(error);
      },
    ),
  );

  return dio;
}
