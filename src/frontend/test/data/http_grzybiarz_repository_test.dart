import 'dart:convert';
import 'dart:typed_data';

import 'package:dio/dio.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:onlyshrooms/data/grzybiarz/http_grzybiarz_repository.dart';

void main() {
  test(
    'list reads minimal user records from the authenticated endpoint',
    () async {
      final adapter = _GrzybiarzeAdapter();
      final repository = HttpGrzybiarzRepository(
        Dio(BaseOptions(baseUrl: 'https://example.test'))
          ..httpClientAdapter = adapter,
      );

      final users = await repository.list();

      expect(adapter.requestedPath, '/api/grzybiarze');
      expect(users, hasLength(1));
      expect(users.single.id, '17');
      expect(users.single.displayName, 'Ada Las');
      expect(users.single.email, isNull);
    },
  );
}

class _GrzybiarzeAdapter implements HttpClientAdapter {
  String? requestedPath;

  @override
  Future<ResponseBody> fetch(
    RequestOptions options,
    Stream<Uint8List>? requestStream,
    Future<void>? cancelFuture,
  ) async {
    requestedPath = options.path;
    return ResponseBody.fromString(
      jsonEncode([
        {'grzybiarzId': 17, 'imie': 'Ada', 'nazwisko': 'Las'},
      ]),
      200,
      headers: {
        Headers.contentTypeHeader: [Headers.jsonContentType],
      },
    );
  }

  @override
  void close({bool force = false}) {}
}
