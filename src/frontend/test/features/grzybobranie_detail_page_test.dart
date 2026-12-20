import 'dart:convert';
import 'dart:typed_data';

import 'package:dio/dio.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:go_router/go_router.dart';
import 'package:onlyshrooms/data/auth/auth_repository.dart';
import 'package:onlyshrooms/data/grzybiarz/http_grzybiarz_repository.dart';
import 'package:onlyshrooms/data/grzybobranie/http_grzybobranie_repository.dart';
import 'package:onlyshrooms/data/zadanie/http_zadanie_repository.dart';
import 'package:onlyshrooms/domain/grzybiarz.dart';
import 'package:onlyshrooms/features/auth/auth_controller.dart';
import 'package:onlyshrooms/features/grzybiarze/grzybiarze_controller.dart';
import 'package:onlyshrooms/features/grzybobrania/detail_page.dart';
import 'package:onlyshrooms/features/grzybobrania/edit_page.dart';
import 'package:onlyshrooms/features/grzybobrania/grzybobrania_controller.dart';
import 'package:onlyshrooms/features/zadania/detail_page.dart';
import 'package:onlyshrooms/features/zadania/zadania_controller.dart';

import '../text_finder.dart';

void main() {
  testWidgets(
    'admin can edit unjoined grzybobranie, manage its tasks and members',
    (tester) async {
      const admin = Grzybiarz(
        id: '99',
        imie: 'Super',
        nazwisko: 'Admin',
        rola: 'Admin',
      );
      final dio = _createDio();

      await tester.pumpWidget(
        ProviderScope(
          overrides: _overrides(dio, admin),
          child: const MaterialApp(home: GrzybobranieDetailPage(id: '1')),
        ),
      );
      await tester.pumpAndSettle();

      // AppBar edit & delete icons visible for admin even when not a member.
      expect(find.byTooltip('Edytuj'), findsOneWidget);
      expect(find.byTooltip('Usuń'), findsOneWidget);

      // Zadania tab: FAB + per-task edit/archive buttons visible.
      await tester.tap(findTextIgnoreCase('Zadania'));
      await tester.pumpAndSettle();
      expect(findTextIgnoreCase('Dodaj zadanie'), findsOneWidget);
      expect(find.byTooltip('Edytuj zadanie'), findsOneWidget);
      expect(find.byTooltip('Archiwizuj zadanie'), findsOneWidget);

      // Członkowie tab: FAB + manage icon for other members visible.
      await tester.tap(findTextIgnoreCase('Członkowie'));
      await tester.pumpAndSettle();
      expect(findTextIgnoreCase('Dodaj członka'), findsOneWidget);
      expect(find.byIcon(Icons.more_vert), findsNWidgets(2));
    },
  );

  testWidgets('regular member cannot edit grzybobranie or manage members', (
    tester,
  ) async {
    const member = Grzybiarz(
      id: '8',
      imie: 'Jan',
      nazwisko: 'Grzyb',
      rola: 'Uzytkownik',
    );
    final dio = _createDio();

    await tester.pumpWidget(
      ProviderScope(
        overrides: _overrides(dio, member),
        child: const MaterialApp(home: GrzybobranieDetailPage(id: '1')),
      ),
    );
    await tester.pumpAndSettle();

    expect(find.byTooltip('Edytuj'), findsNothing);
    expect(find.byTooltip('Usuń'), findsNothing);

    await tester.tap(findTextIgnoreCase('Zadania'));
    await tester.pumpAndSettle();
    expect(findTextIgnoreCase('Dodaj zadanie'), findsOneWidget);
    expect(find.byTooltip('Edytuj zadanie'), findsOneWidget);

    await tester.tap(findTextIgnoreCase('Członkowie'));
    await tester.pumpAndSettle();
    expect(findTextIgnoreCase('Dodaj członka'), findsNothing);
    expect(find.byIcon(Icons.more_vert), findsNothing);
  });

  testWidgets('admin can edit task from unjoined grzybobranie', (tester) async {
    const admin = Grzybiarz(
      id: '99',
      imie: 'Super',
      nazwisko: 'Admin',
      rola: 'Admin',
    );
    final dio = _createDio();

    await tester.pumpWidget(
      ProviderScope(
        overrides: _overrides(dio, admin),
        child: const MaterialApp(home: ZadanieDetailPage(id: '10')),
      ),
    );
    await tester.pumpAndSettle();

    expect(find.byTooltip('Edytuj'), findsOneWidget);
  });

  testWidgets(
    'organizer keeps edit permissions and members after updating grzybobranie',
    (tester) async {
      tester.view.physicalSize = const Size(1200, 1200);
      tester.view.devicePixelRatio = 1.0;
      addTearDown(tester.view.reset);

      const organizer = Grzybiarz(
        id: '7',
        imie: 'Ada',
        nazwisko: 'Las',
        rola: 'Uzytkownik',
      );
      final dio = _createDio();
      final router = GoRouter(
        initialLocation: '/grzybobrania/1',
        routes: [
          GoRoute(
            path: '/grzybobrania/:id',
            builder: (context, state) =>
                GrzybobranieDetailPage(id: state.pathParameters['id']!),
          ),
          GoRoute(
            path: '/grzybobrania/:id/edit',
            builder: (context, state) =>
                GrzybobranieEditPage(id: state.pathParameters['id']),
          ),
        ],
      );

      await tester.pumpWidget(
        ProviderScope(
          overrides: _overrides(dio, organizer),
          child: MaterialApp.router(routerConfig: router),
        ),
      );
      await tester.pumpAndSettle();

      expect(find.byTooltip('Edytuj'), findsOneWidget);
      await tester.tap(find.byTooltip('Edytuj'));
      await tester.pumpAndSettle();

      await tester.enterText(
        findWidgetWithTextIgnoreCase(TextFormField, 'Nazwa'),
        'Zmieniona wyprawa',
      );
      await tester.tap(findWidgetWithTextIgnoreCase(FilledButton, 'Zapisz'));
      await tester.pumpAndSettle();

      // Back on detail page without refresh: title updated AND organizer still can manage.
      expect(findTextIgnoreCase('Grzybobranie „Zmieniona wyprawa”'), findsOneWidget);
      expect(find.byTooltip('Edytuj'), findsOneWidget);
      expect(find.byTooltip('Usuń'), findsOneWidget);

      await tester.tap(findTextIgnoreCase('Członkowie'));
      await tester.pumpAndSettle();
      expect(findTextIgnoreCase('Dodaj członka'), findsOneWidget);
      expect(findTextIgnoreCase('Ada Las'), findsOneWidget);
      expect(findTextIgnoreCase('Jan Grzyb'), findsOneWidget);
      expect(find.byIcon(Icons.more_vert), findsOneWidget);
    },
  );

  testWidgets(
    'archiving a foray task keeps grzybobranieId and hides archived tasks from Zadania tab',
    (tester) async {
      const organizer = Grzybiarz(
        id: '7',
        imie: 'Ada',
        nazwisko: 'Las',
        rola: 'Uzytkownik',
      );
      final adapter = _DetailAdapter();
      final dio = Dio(BaseOptions(baseUrl: 'https://example.test'))
        ..httpClientAdapter = adapter;

      await tester.pumpWidget(
        ProviderScope(
          overrides: _overrides(dio, organizer),
          child: const MaterialApp(home: GrzybobranieDetailPage(id: '1')),
        ),
      );
      await tester.pumpAndSettle();

      await tester.tap(findTextIgnoreCase('Zadania'));
      await tester.pumpAndSettle();

      expect(findTextIgnoreCase('Koszyk'), findsOneWidget);
      expect(findTextIgnoreCase('Stare zadanie'), findsNothing);

      await tester.tap(find.byTooltip('Archiwizuj zadanie'));
      await tester.pumpAndSettle();
      await tester.tap(findWidgetWithTextIgnoreCase(FilledButton, 'Archiwizuj'));
      await tester.pumpAndSettle();

      expect(adapter.lastTaskPutBody?['status'], 'Zarchiwizowane');
      expect(adapter.lastTaskPutBody?['grzybobranieId'], 1);
      expect(findTextIgnoreCase('Koszyk'), findsNothing);
      expect(findTextIgnoreCase('Brak zadań'), findsOneWidget);
    },
  );
}

List<Override> _overrides(Dio dio, Grzybiarz user) => [
  authControllerProvider.overrideWith((ref) => _ReadyAuthController(user)),
  zadanieRepositoryProvider.overrideWithValue(HttpZadanieRepository(dio)),
  grzybobranieRepositoryProvider.overrideWithValue(
    HttpGrzybobranieRepository(dio),
  ),
  grzybiarzRepositoryProvider.overrideWithValue(HttpGrzybiarzRepository(dio)),
];

Dio _createDio() =>
    Dio(BaseOptions(baseUrl: 'https://example.test'))
      ..httpClientAdapter = _DetailAdapter();

class _DetailAdapter implements HttpClientAdapter {
  Map<String, Object?> _event = {
    'grzybobranieId': 1,
    'nazwa': '1',
    'opis': '2',
    'lokalizacja': '1',
    'dataOd': '2026-12-04T00:00:00Z',
    'dataDo': '2026-12-05T00:00:00Z',
    'status': 'PLANOWANE',
  };

  final List<Map<String, Object?>> _tasks = [
    {
      'zadanieId': 10,
      'nazwa': 'Koszyk',
      'grzybobranieId': 1,
      'createdById': 7,
      'assignedToId': 8,
      'status': 'OTWARTE',
    },
    {
      'zadanieId': 11,
      'nazwa': 'Stare zadanie',
      'grzybobranieId': 1,
      'createdById': 7,
      'assignedToId': 8,
      'status': 'ZARCHIWIZOWANE',
    },
  ];

  Map<String, Object?>? lastTaskPutBody;

  @override
  Future<ResponseBody> fetch(
    RequestOptions options,
    Stream<Uint8List>? requestStream,
    Future<void>? cancelFuture,
  ) async {
    if (options.method == 'PUT' && options.path == '/api/grzybobrania/1') {
      final body = Map<String, Object?>.from(options.data as Map);
      _event = {
        ..._event,
        'nazwa': body['nazwa'],
        'opis': body['opis'],
        'lokalizacja': body['lokalizacja'],
        'dataOd': body['dataOd'],
        'dataDo': body['dataDo'],
        'status': body['status'],
      };
      return ResponseBody.fromString(
        jsonEncode(_event),
        200,
        headers: {
          Headers.contentTypeHeader: [Headers.jsonContentType],
        },
      );
    }

    if (options.method == 'PUT' && options.path == '/api/zadania/10') {
      final body = Map<String, Object?>.from(options.data as Map);
      lastTaskPutBody = body;
      _tasks[0] = {
        ..._tasks[0],
        ...body,
        'status': (body['status'] as String).toUpperCase() == 'ZARCHIWIZOWANE'
            ? 'ZARCHIWIZOWANE'
            : body['status'],
      };
      return ResponseBody.fromString(
        jsonEncode(_tasks[0]),
        200,
        headers: {
          Headers.contentTypeHeader: [Headers.jsonContentType],
        },
      );
    }

    final Object response = switch (options.path) {
      '/api/grzybobrania' => [_event],
      '/api/grzybobrania/1' => _event,
      '/api/grzybobrania/1/members' => [
        {
          'grzybiarzId': 7,
          'imie': 'Ada',
          'nazwisko': 'Las',
          'rola': 'Organizator',
        },
        {
          'grzybiarzId': 8,
          'imie': 'Jan',
          'nazwisko': 'Grzyb',
          'rola': 'Grzybiarz',
        },
      ],
      '/api/grzybiarze' => [
        {'grzybiarzId': 7, 'imie': 'Ada', 'nazwisko': 'Las'},
        {'grzybiarzId': 8, 'imie': 'Jan', 'nazwisko': 'Grzyb'},
      ],
      '/api/zadania' => _tasks,
      '/api/zadania/10' => _tasks[0],
      _ => <Object>[],
    };

    return ResponseBody.fromString(
      jsonEncode(response),
      200,
      headers: {
        Headers.contentTypeHeader: [Headers.jsonContentType],
      },
    );
  }

  @override
  void close({bool force = false}) {}
}

class _ReadyAuthController extends AuthController {
  _ReadyAuthController(Grzybiarz user) : super(_TestAuthRepository(user));

  @override
  bool get ready => true;
}

class _TestAuthRepository implements AuthRepository {
  _TestAuthRepository(this._user);

  final Grzybiarz _user;

  @override
  Grzybiarz? get currentUser => _user;

  @override
  bool get isSignedIn => true;

  @override
  Stream<Grzybiarz?> get authStateChanges => const Stream.empty();

  @override
  Future<void> signInWithGoogle({bool register = false}) async {}

  @override
  Future<void> completeGoogleLogin(String token) async {}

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
  Future<void> loginWithEmail({
    required String email,
    required String password,
  }) async {}

  @override
  Future<void> requestPasswordReset(String email) async {}

  @override
  Future<void> resetPassword({
    required String token,
    required String newPassword,
  }) async {}

  @override
  Future<Grzybiarz> updateProfile({
    required String imie,
    required String nazwisko,
    String? email,
  }) async => _user;

  @override
  Future<void> signOut() async {}

  @override
  Future<void> restoreSession() async {}
}
