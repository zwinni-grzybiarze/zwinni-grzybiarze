import 'dart:async';
import 'dart:math';

import 'package:onlyshrooms/data/auth/auth_repository.dart';
import 'package:onlyshrooms/domain/grzybiarz.dart';
import 'package:shared_preferences/shared_preferences.dart';

class StubAuthRepository implements AuthRepository {
  StubAuthRepository();

  static const _prefsKey = 'onlyshrooms_stub_user';
  static const _tokenKey = 'onlyshrooms_stub_token';

  final _controller = StreamController<Grzybiarz?>.broadcast();
  Grzybiarz? _user;

  @override
  Grzybiarz? get currentUser => _user;

  @override
  bool get isSignedIn => _user != null;

  @override
  Stream<Grzybiarz?> get authStateChanges => _controller.stream;

  static final _randomStubId = RegExp(r'^stub-google-[0-9a-f]{6}$');

  @override
  Future<void> restoreSession() async {
    final prefs = await SharedPreferences.getInstance();
    final raw = prefs.getString(_prefsKey);

    if (raw == null || raw.isEmpty) return;

    final parts = raw.split('|');
    if (parts.length < 3) return;

    // Old fixed stub (`stub-google-1` / "Demo Grzybiarz") — re-issue a random
    // identity so chat sessions are distinguishable after the stub upgrade.
    if (!_randomStubId.hasMatch(parts[0])) {
      await signInWithGoogle(register: parts[1] == 'Nowy');
      return;
    }

    _user = Grzybiarz(
      id: parts[0],
      imie: parts[1],
      nazwisko: parts[2],
      email: parts.length > 3 && parts[3].isNotEmpty ? parts[3] : null,
    );
    _controller.add(_user);
  }

  @override
  Future<void> signInWithGoogle({bool register = false}) async {
    // Instant stub — no network. Random id/name so separate browser sessions
    // look like different chat users until a real users table / JWT exists.
    final suffix = Random().nextInt(0xffffff).toRadixString(16).padLeft(6, '0');
    final user = Grzybiarz(
      id: 'stub-google-$suffix',
      imie: register ? 'Nowy' : 'Demo',
      nazwisko: 'Grzybiarz-$suffix',
      email: 'demo-$suffix@onlyshrooms.app',
      isGoogleAccount: true,
    );

    await _saveSession(user, token: 'stub-google-token-${user.id}');
  }

  @override
  Future<void> completeGoogleLogin(String code) async {
    if (code.trim().isEmpty) return;

    final user =
        _user ??
        Grzybiarz(
          id: 'stub-google-${DateTime.now().microsecondsSinceEpoch}',
          imie: 'Google',
          nazwisko: '',
          email: 'google-user@example.com',
        );

    await _saveSession(user, token: code);
  }

  @override
  Future<void> registerWithEmail({
    required String email,
    required String password,
    required String imie,
    required String nazwisko,
  }) async {
    throw UnsupportedError('Stub does not support email registration');
  }

  @override
  Future<void> confirmEmail(String token) async {
    throw UnsupportedError('Stub does not support email confirmation');
  }

  @override
  Future<void> loginWithEmail({
    required String email,
    required String password,
  }) async {
    throw UnsupportedError('Stub does not support email login');
  }

  @override
  Future<void> requestPasswordReset(String email) async {
    throw UnsupportedError('Stub does not support password reset');
  }

  @override
  Future<void> resetPassword({
    required String token,
    required String newPassword,
  }) async {
    throw UnsupportedError('Stub does not support password reset');
  }

  @override
  Future<Grzybiarz> updateProfile({
    required String imie,
    required String nazwisko,
    String? email,
  }) async {
    final user = _user;
    if (user == null) throw StateError('Użytkownik nie jest zalogowany.');
    _user = Grzybiarz(
      id: user.id,
      imie: imie,
      nazwisko: nazwisko,
      email: email ?? user.email,
      pendingEmail: user.pendingEmail,
      rola: user.rola,
      isGoogleAccount: user.isGoogleAccount,
      fields: user.fields,
    );
    _controller.add(_user);
    return _user!;
  }

  Future<void> _saveSession(Grzybiarz user, {required String token}) async {
    _user = user;

    final prefs = await SharedPreferences.getInstance();
    await prefs.setString(
      _prefsKey,
      '${user.id}|${user.imie}|${user.nazwisko}|${user.email ?? ''}',
    );
    await prefs.setString(_tokenKey, token);

    _controller.add(_user);
  }

  @override
  Future<void> signOut() async {
    _user = null;

    final prefs = await SharedPreferences.getInstance();
    await prefs.remove(_prefsKey);
    await prefs.remove(_tokenKey);

    _controller.add(null);
  }

  void dispose() {
    _controller.close();
  }
}
