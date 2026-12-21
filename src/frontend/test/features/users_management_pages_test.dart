import 'dart:convert';
import 'dart:typed_data';

import 'package:dio/dio.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:go_router/go_router.dart';
import 'package:onlyshrooms/data/auth/auth_repository.dart';
import 'package:onlyshrooms/data/grzybiarz/grzybiarz_repository.dart';
import 'package:onlyshrooms/domain/grzybiarz.dart';
import 'package:onlyshrooms/features/auth/auth_controller.dart';
import 'package:onlyshrooms/features/profil/profil_page.dart';
import 'package:onlyshrooms/features/profil/profile_card.dart';
import 'package:onlyshrooms/features/profil/user_profile_page.dart';
import 'package:onlyshrooms/features/profil/users_list_page.dart';

import '../text_finder.dart';

void main() {
  const admin = Grzybiarz(
    id: '1',
    imie: 'Super',
    nazwisko: 'Admin',
    rola: 'Admin',
  );
  const regularUser = Grzybiarz(
    id: '2',
    imie: 'Ada',
    nazwisko: 'Las',
    rola: 'Uzytkownik',
  );

  testWidgets(
    'admin sees delete icon for other users only and deleting refreshes list',
    (tester) async {
      final adapter = _UsersAdapter();
      final dio = Dio(BaseOptions(baseUrl: 'https://example.test'))
        ..httpClientAdapter = adapter;

      await tester.pumpWidget(
        ProviderScope(
          overrides: [
            authControllerProvider.overrideWith(
              (ref) => _ReadyAuthController(admin),
            ),
            grzybiarzRepositoryProvider.overrideWithValue(
              GrzybiarzRepository(dio),
            ),
          ],
          child: const MaterialApp(home: UsersListPage()),
        ),
      );
      await tester.pumpAndSettle();

      // Admin sees 2 users, but delete button only for the other user (not self).
      expect(findTextIgnoreCase('Super Admin'), findsOneWidget);
      expect(findTextIgnoreCase('Ada Las'), findsOneWidget);
      expect(find.byTooltip('Usuń użytkownika'), findsOneWidget);

      await tester.tap(find.byTooltip('Usuń użytkownika'));
      await tester.pumpAndSettle();
      expect(findTextIgnoreCase('Usunąć użytkownika?'), findsOneWidget);

      await tester.tap(findTextIgnoreCase('Usuń'));
      await tester.pumpAndSettle();

      expect(adapter.deletedIds, ['2']);
      expect(findTextIgnoreCase('Ada Las'), findsNothing);
      expect(findTextIgnoreCase('Super Admin'), findsOneWidget);
    },
  );

  testWidgets('regular user does not see delete icons on users list', (
    tester,
  ) async {
    final adapter = _UsersAdapter();
    final dio = Dio(BaseOptions(baseUrl: 'https://example.test'))
      ..httpClientAdapter = adapter;

    await tester.pumpWidget(
      ProviderScope(
        overrides: [
          authControllerProvider.overrideWith(
            (ref) => _ReadyAuthController(regularUser),
          ),
          grzybiarzRepositoryProvider.overrideWithValue(
            GrzybiarzRepository(dio),
          ),
        ],
        child: const MaterialApp(home: UsersListPage()),
      ),
    );
    await tester.pumpAndSettle();

    expect(find.byTooltip('Usuń użytkownika'), findsNothing);
  });

  testWidgets(
    'admin can delete another user from profile page and return to list',
    (tester) async {
      final adapter = _UsersAdapter();
      final dio = Dio(BaseOptions(baseUrl: 'https://example.test'))
        ..httpClientAdapter = adapter;
      final router = GoRouter(
        initialLocation: '/uzytkownicy/2',
        routes: [
          GoRoute(
            path: '/uzytkownicy',
            builder: (context, state) => const UsersListPage(),
          ),
          GoRoute(
            path: '/uzytkownicy/:id',
            builder: (context, state) =>
                UserProfilePage(userId: state.pathParameters['id']!),
          ),
        ],
      );

      await tester.pumpWidget(
        ProviderScope(
          overrides: [
            authControllerProvider.overrideWith(
              (ref) => _ReadyAuthController(admin),
            ),
            grzybiarzRepositoryProvider.overrideWithValue(
              GrzybiarzRepository(dio),
            ),
          ],
          child: MaterialApp.router(routerConfig: router),
        ),
      );
      await tester.pumpAndSettle();

      expect(find.byTooltip('Usuń użytkownika'), findsOneWidget);
      expect(findTextIgnoreCase('Usuń użytkownika'), findsNothing);

      await tester.tap(find.byTooltip('Usuń użytkownika'));
      await tester.pumpAndSettle();
      await tester.tap(findWidgetWithTextIgnoreCase(FilledButton, 'Usuń'));
      await tester.pumpAndSettle();

      expect(adapter.deletedIds, ['2']);
      expect(findTextIgnoreCase('Użytkownicy'), findsOneWidget);
      expect(findTextIgnoreCase('Ada Las'), findsNothing);
      expect(findTextIgnoreCase('Super Admin'), findsOneWidget);
    },
  );

  testWidgets('admin cannot delete own account on profile page', (
    tester,
  ) async {
    final adapter = _UsersAdapter();
    final dio = Dio(BaseOptions(baseUrl: 'https://example.test'))
      ..httpClientAdapter = adapter;

    await tester.pumpWidget(
      ProviderScope(
        overrides: [
          authControllerProvider.overrideWith(
            (ref) => _ReadyAuthController(admin),
          ),
          grzybiarzRepositoryProvider.overrideWithValue(
            GrzybiarzRepository(dio),
          ),
        ],
        child: const MaterialApp(home: UserProfilePage(userId: '1')),
      ),
    );
    await tester.pumpAndSettle();

    expect(find.byTooltip('Usuń użytkownika'), findsNothing);
    expect(findTextIgnoreCase('Usuń użytkownika'), findsNothing);
  });

  testWidgets('regular user does not see delete button on profile page', (
    tester,
  ) async {
    final adapter = _UsersAdapter();
    final dio = Dio(BaseOptions(baseUrl: 'https://example.test'))
      ..httpClientAdapter = adapter;

    await tester.pumpWidget(
      ProviderScope(
        overrides: [
          authControllerProvider.overrideWith(
            (ref) => _ReadyAuthController(regularUser),
          ),
          grzybiarzRepositoryProvider.overrideWithValue(
            GrzybiarzRepository(dio),
          ),
        ],
        child: const MaterialApp(home: UserProfilePage(userId: '1')),
      ),
    );
    await tester.pumpAndSettle();

    expect(find.byTooltip('Usuń użytkownika'), findsNothing);
    expect(findTextIgnoreCase('Usuń użytkownika'), findsNothing);
    expect(find.byType(ProfileCard), findsOneWidget);
    expect(findTextIgnoreCase('Administrator'), findsOneWidget);
  });

  testWidgets('user profile page displays framed card and role badge', (
    tester,
  ) async {
    final adapter = _UsersAdapter();
    final dio = Dio(BaseOptions(baseUrl: 'https://example.test'))
      ..httpClientAdapter = adapter;

    await tester.pumpWidget(
      ProviderScope(
        overrides: [
          authControllerProvider.overrideWith(
            (ref) => _ReadyAuthController(admin),
          ),
          grzybiarzRepositoryProvider.overrideWithValue(
            GrzybiarzRepository(dio),
          ),
        ],
        child: const MaterialApp(home: UserProfilePage(userId: '2')),
      ),
    );
    await tester.pumpAndSettle();

    expect(find.byType(ProfileCard), findsOneWidget);
    expect(find.byType(UserRoleBadge), findsOneWidget);
    expect(findTextIgnoreCase('Użytkownik'), findsOneWidget);
  });

  testWidgets('own profile page displays framed card and current role badge', (
    tester,
  ) async {
    await tester.pumpWidget(
      ProviderScope(
        overrides: [
          authControllerProvider.overrideWith(
            (ref) => _ReadyAuthController(admin),
          ),
        ],
        child: const MaterialApp(home: ProfilPage()),
      ),
    );
    await tester.pumpAndSettle();

    expect(find.byType(ProfileCard), findsOneWidget);
    expect(find.byType(UserRoleBadge), findsOneWidget);
    expect(findTextIgnoreCase('Administrator'), findsOneWidget);
  });
}

class _UsersAdapter implements HttpClientAdapter {
  final List<Map<String, Object>> _users = [
    {'grzybiarzId': 1, 'imie': 'Super', 'nazwisko': 'Admin', 'rola': 'Admin'},
    {'grzybiarzId': 2, 'imie': 'Ada', 'nazwisko': 'Las', 'rola': 'Uzytkownik'},
  ];
  final List<String> deletedIds = [];

  @override
  Future<ResponseBody> fetch(
    RequestOptions options,
    Stream<Uint8List>? requestStream,
    Future<void>? cancelFuture,
  ) async {
    if (options.method == 'DELETE' &&
        options.path.startsWith('/api/grzybiarze/')) {
      final id = options.path.split('/').last;
      deletedIds.add(id);
      _users.removeWhere((u) => u['grzybiarzId'].toString() == id);
      return ResponseBody.fromString('', 204);
    }

    if (options.path == '/api/grzybiarze') {
      return ResponseBody.fromString(
        jsonEncode(_users),
        200,
        headers: {
          Headers.contentTypeHeader: [Headers.jsonContentType],
        },
      );
    }

    if (options.path.startsWith('/api/grzybiarze/')) {
      final id = options.path.split('/').last;
      final match = _users.where((u) => u['grzybiarzId'].toString() == id);
      if (match.isEmpty) {
        return ResponseBody.fromString('', 404);
      }
      return ResponseBody.fromString(
        jsonEncode(match.first),
        200,
        headers: {
          Headers.contentTypeHeader: [Headers.jsonContentType],
        },
      );
    }

    return ResponseBody.fromString('[]', 200);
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
