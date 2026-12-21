import 'dart:typed_data';

import 'package:dio/dio.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:onlyshrooms/core/api_client.dart';

class LogDay {
  const LogDay({required this.date, required this.files});

  final String date;
  final List<String> files;
}

class LogView {
  const LogView({required this.content, required this.truncated});

  final String content;
  final bool truncated;
}

class LogsRepository {
  LogsRepository(this._dio);

  final Dio _dio;

  Future<List<LogDay>> listDays() async {
    final response = await _dio.get<List<dynamic>>('/api/admin/logs');
    return (response.data ?? const [])
        .whereType<Map>()
        .map(
          (item) => LogDay(
            date: item['date'] as String? ?? '',
            files: (item['files'] as List<dynamic>? ?? const [])
                .map((file) => file.toString())
                .toList(),
          ),
        )
        .toList();
  }

  Future<LogView> view({
    required String year,
    required String month,
    required String day,
    required String source,
  }) async {
    final response = await _dio.get<String>(
      '/api/admin/logs/$year/$month/$day/$source',
      options: Options(responseType: ResponseType.plain),
    );
    final truncated =
        response.headers.value('x-log-truncated')?.toLowerCase() == 'true';
    return LogView(content: response.data ?? '', truncated: truncated);
  }

  Future<Uint8List> download({
    required String year,
    required String month,
    required String day,
    required String source,
  }) async {
    final response = await _dio.get<List<int>>(
      '/api/admin/logs/$year/$month/$day/$source',
      queryParameters: {'download': true},
      options: Options(responseType: ResponseType.bytes),
    );
    return Uint8List.fromList(response.data ?? const []);
  }
}

final logsRepositoryProvider = Provider<LogsRepository>((ref) {
  return LogsRepository(createApiClient());
});
