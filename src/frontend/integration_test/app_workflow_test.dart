import 'dart:async';
import 'dart:convert';
import 'dart:typed_data';

import 'package:dio/dio.dart';
import 'package:material_ui/material_ui.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:integration_test/integration_test.dart';
import 'package:onlyshrooms/app.dart';
import 'package:onlyshrooms/data/auth/auth_repository.dart';
import 'package:onlyshrooms/data/chat/chat_hub_client.dart';
import 'package:onlyshrooms/data/chat/mock_chat_repository.dart';
import 'package:onlyshrooms/data/grzybobranie/http_grzybobranie_repository.dart';
import 'package:onlyshrooms/data/zadanie/http_zadanie_repository.dart';
import 'package:onlyshrooms/domain/grzybiarz.dart';
import 'package:onlyshrooms/features/auth/auth_controller.dart';
import 'package:onlyshrooms/features/chat/chat_controller.dart';
import 'package:onlyshrooms/features/grzybobrania/grzybobrania_controller.dart';
import 'package:onlyshrooms/features/zadania/zadania_controller.dart';
import 'package:shared_preferences/shared_preferences.dart';

void main() {
  IntegrationTestWidgetsFlutterBinding.ensureInitialized();

  testWidgets('email sign-in opens the API-backed grzybobrania list', (
    tester,
  ) async {
    final harness = await _launchApp(tester);

    await _signIn(tester);

    expect(find.text('Grzybobrania'), findsOneWidget);
    expect(find.text('Wyprawa integracyjna'), findsOneWidget);

    await _disposeApp(tester, harness);
  });

  testWidgets(
    'archived grzybobranie is hidden until archived filter is enabled',
    (tester) async {
      final harness = await _launchApp(tester);
      await _signIn(tester);

      await tester.tap(find.text('Wyprawa integracyjna'));
      await tester.pumpAndSettle();
      expect(find.text('Grzybobranie „Wyprawa integracyjna”'), findsOneWidget);

      await tester.tap(find.byTooltip('Usuń'));
      await tester.pumpAndSettle();
      await tester.tap(find.widgetWithText(FilledButton, 'Usuń'));
      await tester.pumpAndSettle();
      expect(find.text('Wyprawa integracyjna'), findsNothing);
      expect(harness.api.items['e2e-1']!['status'], 'ZARCHIWIZOWANE');

      await tester.tap(find.byTooltip('Filtry grzybobrań'));
      await tester.pumpAndSettle();
      await tester.tap(find.text('Zarchiwizowane'));
      await tester.pumpAndSettle();
      await tester.tap(find.byTooltip('Filtry grzybobrań'));
      await tester.pumpAndSettle();

      expect(find.text('Wyprawa integracyjna'), findsOneWidget);

      await _disposeApp(tester, harness);
    },
  );
}

Future<_Harness> _launchApp(WidgetTester tester) async {
  SharedPreferences.setMockInitialValues({});
  final auth = _TestAuthRepository();
  final api = _InMemoryApi();
  final dio = Dio(BaseOptions(baseUrl: 'https://integration.test'))
    ..httpClientAdapter = api;
  final chatStore = MockChatStore();

  await tester.pumpWidget(
    ProviderScope(
      overrides: [
        authRepositoryProvider.overrideWithValue(auth),
        grzybobranieRepositoryProvider.overrideWithValue(
          HttpGrzybobranieRepository(dio),
        ),
        zadanieRepositoryProvider.overrideWithValue(HttpZadanieRepository(dio)),
        chatControllerProvider.overrideWith(
          (ref) => ChatController(
            repository: MockChatRepository(chatStore),
            hub: MockChatHubClient(chatStore),
            auth: ref.read(authControllerProvider),
            roomId: 'integration-test',
          ),
        ),
      ],
      child: const OnlyShroomsApp(),
    ),
  );
  await tester.pumpAndSettle();
  return _Harness(auth: auth, api: api, dio: dio);
}

Future<void> _signIn(WidgetTester tester) async {
  await tester.enterText(_fieldWithHint('E-mail'), 'tester@example.test');
  await tester.enterText(_fieldWithHint('Hasło'), 'test-password');
  await tester.tap(find.text('Zaloguj e-mailem'));
  await tester.pumpAndSettle();
}

Finder _fieldWithHint(String hint) => find.byWidgetPredicate(
  (widget) => widget is TextField && widget.decoration?.hintText == hint,
);

Future<void> _disposeApp(WidgetTester tester, _Harness harness) async {
  await tester.pumpWidget(const SizedBox.shrink());
  await harness.auth.close();
  harness.dio.close(force: true);
}

class _Harness {
  const _Harness({required this.auth, required this.api, required this.dio});

  final _TestAuthRepository auth;
  final _InMemoryApi api;
  final Dio dio;
}

class _TestAuthRepository implements AuthRepository {
  final _authChanges = StreamController<Grzybiarz?>.broadcast(sync: true);
  Grzybiarz? _user;

  @override
  Grzybiarz? get currentUser => _user;

  @override
  bool get isSignedIn => _user != null;

  @override
  Stream<Grzybiarz?> get authStateChanges => _authChanges.stream;

  @override
  Future<void> loginWithEmail({
    required String email,
    required String password,
  }) async {
    _user = const Grzybiarz(id: 'e2e-user', imie: 'Test', nazwisko: 'User');
    _authChanges.add(_user);
  }

  @override
  Future<void> restoreSession() async {}

  @override
  Future<void> signOut() async {
    _user = null;
    _authChanges.add(null);
  }

  @override
  Future<void> signInWithGoogle({bool register = false}) async {}

  @override
  Future<void> completeGoogleLogin(String code) async {}

  @override
  Future<void> registerWithEmail({
    required String email,
    required String password,
    required String imie,
    required String nazwisko,
  }) async {}

  @override
  Future<void> confirmEmail(String token) async {}

  @override
  Future<void> requestPasswordReset(String email) async {}

  @override
  Future<void> resetPassword({
    required String token,
    required String newPassword,
  }) async {}

  Future<void> close() => _authChanges.close();
}

class _InMemoryApi implements HttpClientAdapter {
  final Map<String, Map<String, dynamic>> items = {
    'e2e-1': {
      'grzybobranieId': 'e2e-1',
      'nazwa': 'Wyprawa integracyjna',
      'lokalizacja': 'Las testowy',
      'status': 'PLANOWANE',
      'dataOd': '2026-09-01',
      'dataDo': '2026-09-02',
    },
  };

  @override
  Future<ResponseBody> fetch(
    RequestOptions options,
    Stream<Uint8List>? requestStream,
    Future<void>? cancelFuture,
  ) async {
    final path = options.uri.path;
    if (path == '/api/grzybobrania' && options.method == 'GET') {
      return _json(items.values.toList());
    }
    if (path == '/api/zadania' && options.method == 'GET') {
      return _json(<Object>[]);
    }

    final match = RegExp(r'^/api/grzybobrania/([^/]+)$').firstMatch(path);
    if (match != null) {
      final id = match.group(1)!;
      if (options.method == 'GET') {
        final item = items[id];
        return item == null ? _json({'error': 'Not found'}, 404) : _json(item);
      }
      if (options.method == 'PUT' && items.containsKey(id)) {
        items[id] = await _readBody(options, requestStream);
        return ResponseBody.fromString('', 204);
      }
    }

    if (path == '/api/grzybobrania' && options.method == 'POST') {
      final id = 'e2e-${items.length + 1}';
      final item = await _readBody(options, requestStream);
      items[id] = {'grzybobranieId': id, ...item};
      return _json(items[id]!);
    }

    return _json({'error': 'Not found'}, 404);
  }

  Future<Map<String, dynamic>> _readBody(
    RequestOptions options,
    Stream<Uint8List>? requestStream,
  ) async {
    if (requestStream == null) {
      return Map<String, dynamic>.from(options.data as Map);
    }
    final bytes = await requestStream.fold<List<int>>(
      <int>[],
      (buffer, chunk) => buffer..addAll(chunk),
    );
    return Map<String, dynamic>.from(jsonDecode(utf8.decode(bytes)) as Map);
  }

  ResponseBody _json(Object body, [int statusCode = 200]) =>
      ResponseBody.fromString(
        jsonEncode(body),
        statusCode,
        headers: {
          Headers.contentTypeHeader: [Headers.jsonContentType],
        },
      );

  @override
  void close({bool force = false}) {}
}
