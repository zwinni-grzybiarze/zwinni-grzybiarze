import 'dart:convert';
import 'dart:typed_data';

import 'package:dio/dio.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:onlyshrooms/core/api_exception.dart';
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

  test('delete sends DELETE request to user endpoint', () async {
    final adapter = _GrzybiarzeAdapter();
    final repository = HttpGrzybiarzRepository(
      Dio(BaseOptions(baseUrl: 'https://example.test'))
        ..httpClientAdapter = adapter,
    );

    await repository.delete('17');

    expect(adapter.requestedMethod, 'DELETE');
    expect(adapter.requestedPath, '/api/grzybiarze/17');
  });

  test('delete throws server detail message on 403', () async {
    final adapter = _GrzybiarzeAdapter(deleteStatus: 403);
    final repository = HttpGrzybiarzRepository(
      Dio(BaseOptions(baseUrl: 'https://example.test'))
        ..httpClientAdapter = adapter,
    );

    await expectLater(
      repository.delete('17'),
      throwsA(
        isA<ApiException>().having(
          (e) => e.message,
          'message',
          'Administrator nie może usunąć własnego konta.',
        ),
      ),
    );
  });
}

class _GrzybiarzeAdapter implements HttpClientAdapter {
  _GrzybiarzeAdapter({this.deleteStatus = 204});

  final int deleteStatus;
  String? requestedMethod;
  String? requestedPath;

  @override
  Future<ResponseBody> fetch(
    RequestOptions options,
    Stream<Uint8List>? requestStream,
    Future<void>? cancelFuture,
  ) async {
    requestedMethod = options.method;
    requestedPath = options.path;
    if (options.method == 'DELETE') {
      if (deleteStatus == 403) {
        return ResponseBody.fromString(
          jsonEncode({
            'detail': 'Administrator nie może usunąć własnego konta.',
          }),
          403,
          headers: {
            Headers.contentTypeHeader: [Headers.jsonContentType],
          },
        );
      }
      return ResponseBody.fromString('', deleteStatus);
    }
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
