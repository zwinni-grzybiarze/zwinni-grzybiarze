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
}
