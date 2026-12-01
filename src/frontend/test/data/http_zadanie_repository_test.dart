import 'dart:convert';
import 'dart:typed_data';

import 'package:dio/dio.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:onlyshrooms/data/zadanie/http_zadanie_repository.dart';
import 'package:onlyshrooms/domain/status_zadania.dart';
import 'package:onlyshrooms/domain/zadanie.dart';

void main() {
  final tasks = [
    {
      'zadanieId': 1,
      'nazwa': 'Assigned',
      'assignedToId': 7,
      'status': 'OTWARTE',
    },
    {
      'zadanieId': 2,
      'nazwa': 'Created',
      'createdById': 7,
      'status': 'ZAMKNIĘTE',
    },
    {
      'zadanieId': 3,
      'nazwa': 'Both',
      'assignedToId': 7,
      'createdById': 7,
      'status': 'OTWARTE',
    },
    {'zadanieId': 4, 'nazwa': 'Legacy', 'status': 'ZARCHIWIZOWANE'},
    {
      'zadanieId': 6,
      'nazwa': 'Linked archived task',
      'grzybobranieId': 21,
      'assignedToId': 8,
      'status': 'ZARCHIWIZOWANE',
    },
    {
      'zadanieId': 5,
      'nazwa': 'Other',
      'assignedToId': 8,
      'status': 'ZAMKNIĘTE',
    },
  ];

  late HttpZadanieRepository repository;
  late _TasksAdapter adapter;

  setUp(() {
    final dio = Dio(BaseOptions(baseUrl: 'https://example.test'))
      ..httpClientAdapter = adapter = _TasksAdapter(tasks);
    repository = HttpZadanieRepository(dio);
  });

  test(
    'default filters include matching tasks and exclude unowned linked tasks',
    () async {
      final result = await repository.list(size: 10);

      expect(result.content.map((task) => task.nazwa), [
        'Assigned',
        'Created',
        'Both',
      ]);
      expect(adapter.lastQueryParameters, {
        'assignedToMe': true,
        'createdByMe': true,
      });
    },
  );

  test('selected ownership filters are sent to the API', () async {
    final result = await repository.list(
      assignedToMe: false,
      createdByMe: true,
      size: 10,
    );

    expect(result.content.map((task) => task.nazwa), ['Created', 'Both']);
    expect(adapter.lastQueryParameters, {
      'assignedToMe': false,
      'createdByMe': true,
    });
  });

  test('disabling user and status filters returns every task', () async {
    final result = await repository.list(
      assignedToMe: false,
      createdByMe: false,
      statuses: ZadanieStatus.values.toSet(),
      size: 10,
    );

    expect(result.content, hasLength(tasks.length));
  });

  test('default statuses exclude archived tasks, even if linked', () async {
    final result = await repository.list(
      assignedToMe: false,
      createdByMe: false,
      size: 10,
    );

    expect(result.content.map((task) => task.nazwa), [
      'Assigned',
      'Created',
      'Both',
      'Other',
    ]);
  });

  test('selected statuses filter tasks independently', () async {
    final result = await repository.list(
      assignedToMe: false,
      createdByMe: false,
      statuses: {ZadanieStatus.zarchiwizowane},
      size: 10,
    );

    expect(result.content.map((task) => task.nazwa), [
      'Legacy',
      'Linked archived task',
    ]);
  });

  test('update explicitly sends null to clear an assignment', () async {
    await repository.update(
      const Zadanie(id: '1', nazwa: 'Assigned', assignedToId: null),
    );

    expect(adapter.lastPutBody, containsPair('assignedToId', isNull));
  });
}

class _TasksAdapter implements HttpClientAdapter {
  _TasksAdapter(this.tasks);

  final List<Map<String, Object>> tasks;
  Map<String, dynamic>? lastPutBody;
  Map<String, dynamic>? lastQueryParameters;

  @override
  Future<ResponseBody> fetch(
    RequestOptions options,
    Stream<Uint8List>? requestStream,
    Future<void>? cancelFuture,
  ) async {
    if (options.method == 'PUT') {
      final data = options.data;
      if (data is String) {
        lastPutBody = Map<String, dynamic>.from(jsonDecode(data) as Map);
      } else if (data is Map) {
        lastPutBody = Map<String, dynamic>.from(data);
      }

      return ResponseBody.fromString('{}', 200);
    }

    if (options.path != '/api/zadania') {
      return ResponseBody.fromString(
        jsonEncode(tasks.first),
        200,
        headers: {
          Headers.contentTypeHeader: [Headers.jsonContentType],
        },
      );
    }

    lastQueryParameters = options.queryParameters;
    final assignedToMe = options.queryParameters['assignedToMe'] != false;
    final createdByMe = options.queryParameters['createdByMe'] != false;
    final filtered = !assignedToMe && !createdByMe
        ? tasks
        : tasks.where((task) {
            return (assignedToMe && task['assignedToId'] == 7) ||
                (createdByMe && task['createdById'] == 7);
          }).toList();

    return ResponseBody.fromString(
      jsonEncode(filtered),
      200,
      headers: {
        Headers.contentTypeHeader: [Headers.jsonContentType],
      },
    );
  }

  @override
  void close({bool force = false}) {}
}
