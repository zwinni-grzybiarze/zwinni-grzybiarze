import 'dart:async';
import 'dart:convert';

import 'package:onlyshrooms/core/api_client.dart';
import 'package:onlyshrooms/core/config.dart';
import 'package:signalr_netcore/signalr_client.dart';

class TaskAssignedEvent {
  const TaskAssignedEvent({
    required this.zadanieId,
    required this.assignedToId,
  });

  final String zadanieId;
  final String assignedToId;

  factory TaskAssignedEvent.fromJson(Map<String, dynamic> json) {
    return TaskAssignedEvent(
      zadanieId: (json['zadanieId'] ?? json['ZadanieId']).toString(),
      assignedToId: (json['assignedToId'] ?? json['AssignedToId']).toString(),
    );
  }
}

abstract class ZadanieHubClient {
  Stream<TaskAssignedEvent> get assignments;
  Future<void> connect({required String userId});
  Future<void> disconnect();
}

class SignalRZadanieHubClient implements ZadanieHubClient {
  SignalRZadanieHubClient({String? hubUrl})
    : _hubUrl = hubUrl ?? '${AppConfig.apiBase}/hubs/notifications';

  final String _hubUrl;
  final _controller = StreamController<TaskAssignedEvent>.broadcast();
  HubConnection? _connection;
  bool _joined = false;

  @override
  Stream<TaskAssignedEvent> get assignments => _controller.stream;

  @override
  Future<void> connect({required String userId}) async {
    await disconnect();

    final connection = HubConnectionBuilder()
        .withUrl(
          _hubUrl,
          options: HttpConnectionOptions(
            accessTokenFactory: () async => await readStoredJwt() ?? '',
          ),
        )
        .withAutomaticReconnect()
        .build();

    connection.on('TaskAssigned', _onTaskAssigned);
    connection.onreconnected(({connectionId}) async {
      if (!_joined) return;
      try {
        // Group membership is derived from JWT claims on the server.
        await connection.invoke('JoinUser');
      } catch (_) {
        // Reconnect will retry; list can still be refreshed manually.
      }
    });

    await connection.start();
    await connection.invoke('JoinUser');
    _connection = connection;
    _joined = true;
  }

  void _onTaskAssigned(List<Object?>? args) {
    if (args == null || args.isEmpty) return;
    final map = _asStringKeyedMap(args.first);
    if (map == null) return;
    _controller.add(TaskAssignedEvent.fromJson(map));
  }

  static Map<String, dynamic>? _asStringKeyedMap(Object? raw) {
    if (raw is Map<String, dynamic>) return raw;
    if (raw is Map) {
      return raw.map((key, value) => MapEntry(key.toString(), value));
    }
    if (raw is String) {
      final decoded = jsonDecode(raw);
      if (decoded is Map) {
        return decoded.map((key, value) => MapEntry(key.toString(), value));
      }
    }
    return null;
  }

  @override
  Future<void> disconnect() async {
    final connection = _connection;
    _connection = null;
    _joined = false;
    if (connection == null) return;
    connection.off('TaskAssigned');
    try {
      await connection.stop();
    } catch (_) {
      // Best-effort teardown.
    }
  }
}

class MockZadanieHubClient implements ZadanieHubClient {
  final _controller = StreamController<TaskAssignedEvent>.broadcast();

  @override
  Stream<TaskAssignedEvent> get assignments => _controller.stream;

  void emit(TaskAssignedEvent event) => _controller.add(event);

  @override
  Future<void> connect({required String userId}) async {}

  @override
  Future<void> disconnect() async {}
}
