import 'dart:convert';
import 'dart:typed_data';

import 'package:dio/dio.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:onlyshrooms/data/auth/auth_repository.dart';
import 'package:onlyshrooms/data/grzybobranie/http_grzybobranie_repository.dart';
import 'package:onlyshrooms/data/grzybiarz/http_grzybiarz_repository.dart';
import 'package:onlyshrooms/data/zadanie/http_zadanie_repository.dart';
import 'package:onlyshrooms/domain/grzybiarz.dart';
import 'package:onlyshrooms/features/auth/auth_controller.dart';
import 'package:onlyshrooms/features/grzybobrania/grzybobrania_controller.dart';
import 'package:onlyshrooms/features/grzybiarze/grzybiarze_controller.dart';
import 'package:onlyshrooms/features/zadania/detail_page.dart';
import 'package:onlyshrooms/features/zadania/edit_page.dart';
import 'package:onlyshrooms/features/zadania/list_page.dart';
import 'package:onlyshrooms/features/zadania/zadania_controller.dart';

void main() {
  testWidgets('edit page has read-only creator and user assignment options', (
    tester,
  ) async {
    final dio = _createDio();
    await tester.pumpWidget(
      ProviderScope(
        overrides: _overrides(dio),
        child: const MaterialApp(home: ZadanieEditPage()),
      ),
    );
    await tester.pumpAndSettle();

    final creatorField = find.ancestor(
      of: find.text('Utworzone przez'),
      matching: find.byType(TextFormField),
    );
    final creatorTextInput = tester.widget<EditableText>(
      find.descendant(of: creatorField, matching: find.byType(EditableText)),
    );

    expect(creatorTextInput.readOnly, isTrue);
    expect(find.text('Przypisane do'), findsOneWidget);
    final assigneeDropdown = find.ancestor(
      of: find.text('Przypisane do'),
      matching: find.byType(DropdownButtonFormField<String>),
    );
    await tester.tap(assigneeDropdown);
    await tester.pumpAndSettle();
    expect(find.text('Ada Las'), findsOneWidget);
  });

  testWidgets('detail page labels creator and assignee by name', (
    tester,
  ) async {
    final dio = _createDio();
    await tester.pumpWidget(
      ProviderScope(
        overrides: _overrides(dio),
        child: const MaterialApp(home: ZadanieDetailPage(id: '1')),
      ),
    );
    await tester.pumpAndSettle();

    expect(find.text('Utworzone przez'), findsOneWidget);
    expect(find.text('Przypisane do'), findsOneWidget);
    expect(find.text('Ada Las'), findsNWidgets(2));
  });

  testWidgets('task list labels creator and assignee by name', (tester) async {
    final dio = _createDio();
    await tester.pumpWidget(
      ProviderScope(
        overrides: _overrides(dio),
        child: const MaterialApp(home: ZadaniaListPage()),
      ),
    );
    await tester.pumpAndSettle();

    expect(find.text('Utworzył: Ada Las'), findsOneWidget);
    expect(find.text('Przydzielone do: Ada Las'), findsOneWidget);
  });
}

List<Override> _overrides(Dio dio) => [
  authControllerProvider.overrideWith((ref) => _ReadyAuthController()),
  zadanieRepositoryProvider.overrideWithValue(HttpZadanieRepository(dio)),
  grzybobranieRepositoryProvider.overrideWithValue(
    HttpGrzybobranieRepository(dio),
  ),
  grzybiarzRepositoryProvider.overrideWithValue(HttpGrzybiarzRepository(dio)),
];

Dio _createDio() =>
    Dio(BaseOptions(baseUrl: 'https://example.test'))
      ..httpClientAdapter = _ZadaniaPagesAdapter();

class _ZadaniaPagesAdapter implements HttpClientAdapter {
  @override
  Future<ResponseBody> fetch(
    RequestOptions options,
    Stream<Uint8List>? requestStream,
    Future<void>? cancelFuture,
  ) async {
    final Object response = switch (options.path) {
      '/api/grzybiarze' => [
        {'grzybiarzId': 7, 'imie': 'Ada', 'nazwisko': 'Las'},
      ],
      '/api/zadania' => [
        {
          'zadanieId': 1,
          'nazwa': 'Zadanie testowe',
          'createdById': 7,
          'assignedToId': 7,
          'status': 'OTWARTE',
        },
      ],
      '/api/zadania/1' => {
        'zadanieId': 1,
        'nazwa': 'Zadanie testowe',
        'createdById': 7,
        'assignedToId': 7,
        'status': 'OTWARTE',
      },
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
  _ReadyAuthController() : super(_TestAuthRepository());

  @override
  bool get ready => true;
}

class _TestAuthRepository implements AuthRepository {
  static const _user = Grzybiarz(id: '7', imie: 'Ada', nazwisko: 'Las');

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
