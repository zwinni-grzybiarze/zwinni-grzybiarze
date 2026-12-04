import 'package:dio/dio.dart';
import 'package:onlyshrooms/data/grzybiarz/grzybiarz_repository.dart';
import 'package:onlyshrooms/domain/grzybiarz.dart';

class HttpGrzybiarzRepository implements GrzybiarzRepository {
  HttpGrzybiarzRepository(this._dio);

  final Dio _dio;

  @override
  Future<List<Grzybiarz>> list() async {
    final response = await _dio.get<List<dynamic>>('/api/grzybiarze');
    return (response.data ?? const <dynamic>[])
        .map((item) => Grzybiarz.fromJson(item as Map<String, dynamic>))
        .toList();
  }

  @override
  Future<Grzybiarz> getById(String id) async {
    final response = await _dio.get<Map<String, dynamic>>(
      '/api/grzybiarze/$id',
    );
    final data = response.data;
    if (data == null) {
      throw StateError('Nie znaleziono użytkownika.');
    }
    return Grzybiarz.fromJson(data);
  }

  @override
  Future<void> delete(String id) async {
    try {
      await _dio.delete<void>('/api/grzybiarze/$id');
    } on DioException catch (e) {
      final data = e.response?.data;
      if (data is Map) {
        final message = data['message'] ?? data['detail'] ?? data['title'];
        if (message is String && message.trim().isNotEmpty) {
          throw StateError(message);
        }
      }
      throw StateError('Nie udało się usunąć użytkownika.');
    }
  }
}
