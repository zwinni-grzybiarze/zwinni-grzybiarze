import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:go_router/go_router.dart';
import 'package:onlyshrooms/data/auth/auth_repository.dart';
import 'package:onlyshrooms/data/chat/chat_hub_client.dart';
import 'package:onlyshrooms/data/chat/mock_chat_repository.dart';
import 'package:onlyshrooms/domain/grzybiarz.dart';
import 'package:onlyshrooms/features/auth/auth_controller.dart';
import 'package:onlyshrooms/features/chat/chat_controller.dart';
import 'package:onlyshrooms/features/shell/main_shell.dart';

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

  Future<void> pumpShell(WidgetTester tester, Grzybiarz user) async {
    final store = MockChatStore();
    final router = GoRouter(
      initialLocation: '/',
      routes: [
        StatefulShellRoute.indexedStack(
          builder: (context, state, navigationShell) =>
              MainShell(navigationShell: navigationShell),
          branches: [
            StatefulShellBranch(
              routes: [
                GoRoute(path: '/', builder: (_, _) => const SizedBox()),
              ],
            ),
            StatefulShellBranch(
              routes: [
                GoRoute(path: '/zadania', builder: (_, _) => const SizedBox()),
              ],
            ),
            StatefulShellBranch(
              routes: [
                GoRoute(path: '/chat', builder: (_, _) => const SizedBox()),
              ],
            ),
            StatefulShellBranch(
              routes: [
                GoRoute(path: '/profil', builder: (_, _) => const SizedBox()),
              ],
            ),
            StatefulShellBranch(
              routes: [
                GoRoute(
                  path: '/zarzadzanie',
                  builder: (_, _) => const SizedBox(),
                ),
              ],
            ),
          ],
        ),
      ],
    );

    await tester.pumpWidget(
      ProviderScope(
        overrides: [
          authControllerProvider.overrideWith(
            (ref) => _ReadyAuthController(user),
          ),
          mockChatStoreProvider.overrideWithValue(store),
          chatRepositoryProvider.overrideWithValue(MockChatRepository(store)),
          chatHubClientProvider.overrideWithValue(MockChatHubClient(store)),
        ],
        child: MaterialApp.router(routerConfig: router),
      ),
    );
    await tester.pumpAndSettle();
  }

  testWidgets('admin sees Zarządzanie tab', (tester) async {
    await pumpShell(tester, admin);
    expect(find.text('Zarządzanie'), findsOneWidget);
  });

  testWidgets('regular user does not see Zarządzanie tab', (tester) async {
    await pumpShell(tester, regularUser);
    expect(find.text('Zarządzanie'), findsNothing);
    expect(find.text('Profil'), findsOneWidget);
  });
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
  }) async =>
      _user;

  @override
  Future<void> signOut() async {}

  @override
  Future<void> restoreSession() async {}
}
