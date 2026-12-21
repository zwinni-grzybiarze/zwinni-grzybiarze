import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:onlyshrooms/app_theme.dart';
import 'package:onlyshrooms/core/navigation.dart';
import 'package:onlyshrooms/core/user_facing_error.dart';
import 'package:onlyshrooms/data/grzybiarz/grzybiarz_repository.dart';
import 'package:onlyshrooms/domain/grzybiarz.dart';
import 'package:onlyshrooms/features/auth/auth_controller.dart';
import 'package:onlyshrooms/features/profil/delete_user_action.dart';

final usersListProvider = FutureProvider.autoDispose<List<Grzybiarz>>((ref) {
  final repository = ref.watch(grzybiarzRepositoryProvider);
  return repository.list();
});

class UsersListPage extends ConsumerWidget {
  const UsersListPage({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final async = ref.watch(usersListProvider);
    final me = ref.watch(authControllerProvider).user;
    final isAdmin = me?.isAdmin == true;
    final cream = OnlyShroomsTheme.cream;

    return Scaffold(
      appBar: AppBar(
        backgroundColor: OnlyShroomsTheme.forest,
        foregroundColor: Colors.white,
        elevation: 0,
        scrolledUnderElevation: 0,
        surfaceTintColor: Colors.transparent,
        shadowColor: Colors.transparent,
        leading: BackButton(onPressed: () => popOrGo(context, '/profil')),
        title: const Text('Użytkownicy'),
      ),
      body: async.when(
        loading: () => const Center(
          child: CircularProgressIndicator(color: OnlyShroomsTheme.cream),
        ),
        error: (e, _) => Center(
          child: Padding(
            padding: const EdgeInsets.all(24),
            child: Text(
              formatUserFacingError(e, prefix: 'Nie udało się wczytać listy.'),
              style: TextStyle(color: cream),
              textAlign: TextAlign.center,
            ),
          ),
        ),
        data: (users) {
          if (users.isEmpty) {
            return Center(
              child: Text(
                'Brak użytkowników.',
                style: TextStyle(color: cream.withValues(alpha: 0.85)),
              ),
            );
          }
          return ListView.separated(
            padding: const EdgeInsets.fromLTRB(16, 16, 16, 24),
            itemCount: users.length,
            separatorBuilder: (_, _) => const SizedBox(height: 8),
            itemBuilder: (context, index) {
              final user = users[index];
              final canDelete = isAdmin && user.id != me?.id;
              return Material(
                color: Colors.white.withValues(alpha: 0.08),
                borderRadius: BorderRadius.circular(8),
                child: ListTile(
                  title: Text(user.displayName, style: TextStyle(color: cream)),
                  trailing: canDelete
                      ? Row(
                          mainAxisSize: MainAxisSize.min,
                          children: [
                            IconButton(
                              tooltip: 'Usuń użytkownika',
                              icon: Icon(
                                Icons.delete_outline,
                                color: cream.withValues(alpha: 0.85),
                              ),
                              onPressed: () =>
                                  confirmAndDeleteUser(context, ref, user),
                            ),
                            Icon(
                              Icons.chevron_right,
                              color: cream.withValues(alpha: 0.7),
                            ),
                          ],
                        )
                      : Icon(
                          Icons.chevron_right,
                          color: cream.withValues(alpha: 0.7),
                        ),
                  onTap: () => context.push('/uzytkownicy/${user.id}'),
                ),
              );
            },
          );
        },
      ),
    );
  }
}
