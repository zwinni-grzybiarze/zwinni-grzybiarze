import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:onlyshrooms/app_theme.dart';
import 'package:onlyshrooms/core/navigation.dart';
import 'package:onlyshrooms/data/grzybiarz/grzybiarz_repository.dart';
import 'package:onlyshrooms/domain/grzybiarz.dart';
import 'package:onlyshrooms/features/auth/auth_controller.dart';
import 'package:onlyshrooms/features/profil/delete_user_action.dart';
import 'package:onlyshrooms/ui/forest_chrome.dart';
import 'package:onlyshrooms/core/responsive.dart';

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

    return Scaffold(
      appBar: ForestAppBar(
        leading: BackButton(onPressed: () => popOrGo(context, '/profil')),
        title: const Text('Użytkownicy'),
      ),
      body: async.when(
        loading: () => const Center(
          child: CircularProgressIndicator(color: OnlyShroomsTheme.cream),
        ),
        error: (e, _) => EmptyForestMessage('Nie udało się wczytać listy: $e'),
        data: (users) {
          if (users.isEmpty) {
            return const EmptyForestMessage('Brak użytkowników.');
          }
          return AdaptivePage(
            child: ListView.separated(
              itemCount: users.length,
              separatorBuilder: (_, _) => const SizedBox(height: 8),
              itemBuilder: (context, index) {
                final user = users[index];
                final canDelete = isAdmin && user.id != me?.id;
                return ForestListCard(
                  accent: user.rola == 'Admin'
                      ? OnlyShroomsTheme.leaf
                      : OnlyShroomsTheme.moss,
                  child: ListTile(
                    contentPadding: const EdgeInsets.symmetric(
                      horizontal: 16,
                      vertical: 6,
                    ),
                    leading: CircleAvatar(
                      backgroundColor: user.rola == 'Admin'
                          ? OnlyShroomsTheme.leaf
                          : OnlyShroomsTheme.moss,
                      foregroundColor: OnlyShroomsTheme.cream,
                      child: Text(
                        user.imie.isNotEmpty ? user.imie[0].toUpperCase() : '?',
                      ),
                    ),
                    title: Text(
                      user.displayName,
                      style: const TextStyle(fontWeight: FontWeight.w600),
                    ),
                    subtitle: Padding(
                      padding: const EdgeInsets.only(top: 4),
                      child: Align(
                        alignment: Alignment.centerLeft,
                        child: StatusPill(
                          label: Grzybiarz.formatRole(user.rola),
                          color: user.rola == 'Admin'
                              ? OnlyShroomsTheme.leaf
                              : OnlyShroomsTheme.moss,
                        ),
                      ),
                    ),
                    trailing: canDelete
                        ? Row(
                            mainAxisSize: MainAxisSize.min,
                            children: [
                              IconButton(
                                tooltip: 'Usuń użytkownika',
                                icon: const Icon(Icons.delete_outline),
                                onPressed: () =>
                                    confirmAndDeleteUser(context, ref, user),
                              ),
                              const Icon(Icons.chevron_right),
                            ],
                          )
                        : const Icon(Icons.chevron_right),
                    onTap: () => context.push('/uzytkownicy/${user.id}'),
                  ),
                );
              },
            ),
          );
        },
      ),
    );
  }
}
