import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:onlyshrooms/app_theme.dart';
import 'package:onlyshrooms/features/auth/auth_controller.dart';
import 'package:onlyshrooms/features/profil/edit_profile_dialog.dart';
import 'package:onlyshrooms/features/profil/profile_card.dart';

class ProfilPage extends ConsumerWidget {
  const ProfilPage({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final auth = ref.watch(authControllerProvider);
    final user = auth.user;
    final cream = OnlyShroomsTheme.cream;

    return Scaffold(
      body: SafeArea(
        child: Padding(
          padding: const EdgeInsets.fromLTRB(24, 24, 24, 12),
          child: Column(
            children: [
              Expanded(
                child: Center(
                  child: SingleChildScrollView(
                    child: ProfileCard(
                      child: Column(
                        mainAxisSize: MainAxisSize.min,
                        children: [
                          if (user != null) ...[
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
                                radius: 36,
                                backgroundColor: OnlyShroomsTheme.moss,
                                child: Text(
                                  _initials(user.imie, user.nazwisko),
                                  style: const TextStyle(
                                    color: OnlyShroomsTheme.cream,
                                    fontSize: 24,
                                    fontWeight: FontWeight.w700,
                                  ),
                                ),
                              ),
                            ),
                            const SizedBox(height: 16),
                            Text(
                              user.displayName,
                              style: Theme.of(
                                context,
                              ).textTheme.headlineSmall?.copyWith(color: cream),
                              textAlign: TextAlign.center,
                            ),
                            const SizedBox(height: 10),
                            UserRoleBadge(rola: user.rola),
                            if (user.email != null) ...[
                              const SizedBox(height: 10),
                              Text(
                                user.email!,
                                style: Theme.of(context).textTheme.bodyMedium
                                    ?.copyWith(
                                      color: cream.withValues(alpha: 0.9),
                                    ),
                                textAlign: TextAlign.center,
                              ),
                            ],
                            if (user.pendingEmail != null)
                              Padding(
                                padding: const EdgeInsets.only(top: 6),
                                child: Text(
                                  'Oczekujące potwierdzenie: ${user.pendingEmail}',
                                  style: TextStyle(
                                    color: cream.withValues(alpha: 0.8),
                                  ),
                                  textAlign: TextAlign.center,
                                ),
                              ),
                            const SizedBox(height: 24),
                            SizedBox(
                              width: double.infinity,
                              child: FilledButton.icon(
                                onPressed: () async {
                                  final updated = await showDialog<bool>(
                                    context: context,
                                    builder: (_) =>
                                        EditProfileDialog(user: user),
                                  );
                                  if (updated == true && context.mounted) {
                                    ScaffoldMessenger.of(context).showSnackBar(
                                      const SnackBar(
                                        content: Text('Profil zaktualizowany.'),
                                      ),
                                    );
                                  }
                                },
                                icon: const Icon(Icons.edit_outlined),
                                label: const Text('Edytuj profil'),
                                style: FilledButton.styleFrom(
                                  minimumSize: const Size.fromHeight(48),
                                  backgroundColor: OnlyShroomsTheme.paper,
                                  foregroundColor: OnlyShroomsTheme.bark,
                                ),
                              ),
                            ),
                            const SizedBox(height: 10),
                            SizedBox(
                              width: double.infinity,
                              child: FilledButton.icon(
                                onPressed: () => context.push('/uzytkownicy'),
                                icon: const Icon(Icons.groups_outlined),
                                label: const Text('Wszyscy użytkownicy'),
                                style: FilledButton.styleFrom(
                                  minimumSize: const Size.fromHeight(48),
                                  backgroundColor: OnlyShroomsTheme.paper,
                                  foregroundColor: OnlyShroomsTheme.bark,
                                ),
                              ),
                            ),
                            Padding(
                              padding: const EdgeInsets.symmetric(vertical: 18),
                              child: Divider(
                                color: cream.withValues(alpha: 0.22),
                              ),
                            ),
                          ],
                          SizedBox(
                            width: double.infinity,
                            child: FilledButton.icon(
                              onPressed: () async {
                                await ref
                                    .read(authControllerProvider.notifier)
                                    .signOut();
                                if (context.mounted) context.go('/login');
                              },
                              style: FilledButton.styleFrom(
                                minimumSize: const Size.fromHeight(48),
                              ),
                              icon: const Icon(Icons.logout),
                              label: const Text('Wyloguj'),
                            ),
                          ),
                        ],
                      ),
                    ),
                  ),
                ),
              ),
              const SizedBox(height: 8),
              Text(
                'Mushroom icons created by Magnific - Flaticon',
                textAlign: TextAlign.center,
                style: Theme.of(context).textTheme.bodySmall?.copyWith(
                  color: cream.withValues(alpha: 0.7),
                ),
              ),
            ],
          ),
        ),
      ),
    );
  }

  static String _initials(String imie, String nazwisko) {
    final a = imie.isNotEmpty ? imie[0] : '';
    final b = nazwisko.isNotEmpty ? nazwisko[0] : '';
    final value = '$a$b'.toUpperCase();
    return value.isEmpty ? '?' : value;
  }
}
