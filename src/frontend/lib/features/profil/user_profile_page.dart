import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:onlyshrooms/app_theme.dart';
import 'package:onlyshrooms/core/navigation.dart';
import 'package:onlyshrooms/core/responsive.dart';
import 'package:onlyshrooms/data/grzybiarz/grzybiarz_repository.dart';
import 'package:onlyshrooms/domain/grzybiarz.dart';
import 'package:onlyshrooms/features/auth/auth_controller.dart';
import 'package:onlyshrooms/features/profil/delete_user_action.dart';
import 'package:onlyshrooms/features/profil/profile_card.dart';
import 'package:onlyshrooms/ui/forest_chrome.dart';

final _userProfileProvider = FutureProvider.autoDispose
    .family<Grzybiarz, String>((ref, id) {
      final repository = ref.watch(grzybiarzRepositoryProvider);
      return repository.getById(id);
    });

class UserProfilePage extends ConsumerWidget {
  const UserProfilePage({super.key, required this.userId});

  final String userId;

  Future<void> _deleteUser(
    BuildContext context,
    WidgetRef ref,
    Grzybiarz user,
  ) async {
    final deleted = await confirmAndDeleteUser(context, ref, user);
    if (deleted && context.mounted) {
      popOrGo(context, '/uzytkownicy');
    }
  }

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final async = ref.watch(_userProfileProvider(userId));
    final me = ref.watch(authControllerProvider).user;
    final cream = OnlyShroomsTheme.cream;
    final isSelf = me?.id == userId;
    final canDelete = me?.isAdmin == true && !isSelf;
    final loadedUser = async.valueOrNull;

    return Scaffold(
      appBar: ForestAppBar(
        leading: BackButton(onPressed: () => popOrGo(context, '/uzytkownicy')),
        title: const Text('Profil'),
        actions: [
          if (canDelete && loadedUser != null) ...[
            AppBarOutlineButton(
              label: 'Usuń',
              tooltip: 'Usuń użytkownika',
              icon: Icons.delete_outline,
              compact: context.isCompact,
              iconAtEnd: true,
              onPressed: () => _deleteUser(context, ref, loadedUser),
            ),
            const SizedBox(width: 12),
          ],
        ],
      ),
      body: async.when(
        loading: () => const Center(
          child: CircularProgressIndicator(color: OnlyShroomsTheme.cream),
        ),
        error: (e, _) =>
            EmptyForestMessage('Nie udało się wczytać profilu: $e'),
        data: (user) {
          final email = isSelf ? (me?.email ?? user.email) : null;
          final effectiveRole = isSelf ? (me?.rola ?? user.rola) : user.rola;
          return Center(
            child: SingleChildScrollView(
              padding: const EdgeInsets.all(24),
              child: ProfileCard(
                child: Column(
                  mainAxisSize: MainAxisSize.min,
                  children: [
                    Container(
                      padding: const EdgeInsets.all(3),
                      decoration: BoxDecoration(
                        shape: BoxShape.circle,
                        border: Border.all(
                          color: cream.withValues(alpha: 0.45),
                          width: 1.5,
                        ),
                      ),
                      child: CircleAvatar(
                        radius: 44,
                        backgroundColor: OnlyShroomsTheme.moss,
                        child: Text(
                          _initials(user),
                          style: const TextStyle(
                            color: OnlyShroomsTheme.cream,
                            fontSize: 28,
                            fontWeight: FontWeight.w700,
                          ),
                        ),
                      ),
                    ),
                    const SizedBox(height: 20),
                    Text(
                      user.displayName,
                      textAlign: TextAlign.center,
                      style: Theme.of(context).textTheme.headlineSmall
                          ?.copyWith(color: cream, fontWeight: FontWeight.w600),
                    ),
                    const SizedBox(height: 10),
                    UserRoleBadge(rola: effectiveRole),
                    if (email != null && email.isNotEmpty) ...[
                      const SizedBox(height: 12),
                      Text(
                        email,
                        textAlign: TextAlign.center,
                        style: TextStyle(color: cream.withValues(alpha: 0.85)),
                      ),
                    ],
                    if (user.pendingEmail != null)
                      Padding(
                        padding: const EdgeInsets.only(top: 8),
                        child: Text(
                          'Oczekujące potwierdzenie: ${user.pendingEmail}',
                          textAlign: TextAlign.center,
                          style: TextStyle(
                            color: cream.withValues(alpha: 0.85),
                          ),
                        ),
                      ),
                  ],
                ),
              ),
            ),
          );
        },
      ),
    );
  }

  static String _initials(Grzybiarz user) {
    final a = user.imie.isNotEmpty ? user.imie[0] : '';
    final b = user.nazwisko.isNotEmpty ? user.nazwisko[0] : '';
    final value = '$a$b'.toUpperCase();
    return value.isEmpty ? '?' : value;
  }
}
