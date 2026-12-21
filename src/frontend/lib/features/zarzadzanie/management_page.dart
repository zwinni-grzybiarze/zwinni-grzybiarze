import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:onlyshrooms/app_theme.dart';
import 'package:onlyshrooms/core/download_file.dart';
import 'package:onlyshrooms/core/responsive.dart';
import 'package:onlyshrooms/core/user_facing_error.dart';
import 'package:onlyshrooms/data/logs/logs_repository.dart';

final logDaysProvider = FutureProvider.autoDispose<List<LogDay>>((ref) {
  return ref.watch(logsRepositoryProvider).listDays();
});

class ManagementPage extends ConsumerWidget {
  const ManagementPage({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final async = ref.watch(logDaysProvider);
    const cream = OnlyShroomsTheme.cream;

    return Scaffold(
      body: AdaptivePage(
        child: async.when(
          loading: () => const Center(
            child: CircularProgressIndicator(color: cream),
          ),
          error: (error, _) => Center(
            child: Text(
              formatUserFacingError(error, prefix: 'Nie udało się wczytać logów.'),
              style: const TextStyle(color: cream),
              textAlign: TextAlign.center,
            ),
          ),
          data: (days) {
            if (days.isEmpty) {
              return const Center(
                child: Text(
                  'Brak zapisanych logów.',
                  style: TextStyle(color: cream),
                ),
              );
            }

            return ListView(
              children: [
                Text(
                  'Logi',
                  style: Theme.of(context).textTheme.headlineSmall?.copyWith(
                    color: cream,
                  ),
                ),
                const SizedBox(height: 8),
                const Text(
                  'Wybierz dzień, a potem plik front, back albo database.',
                  style: TextStyle(color: cream),
                ),
                const SizedBox(height: 16),
                for (final day in days) _DayCard(day: day),
              ],
            );
          },
        ),
      ),
    );
  }
}

class _DayCard extends ConsumerWidget {
  const _DayCard({required this.day});

  final LogDay day;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final parts = day.date.split('-');
    final year = parts.isNotEmpty ? parts[0] : '';
    final month = parts.length > 1 ? parts[1] : '';
    final dayOfMonth = parts.length > 2 ? parts[2] : '';

    return Card(
      color: Colors.white.withValues(alpha: 0.92),
      elevation: 0,
      shape: RoundedRectangleBorder(
        borderRadius: BorderRadius.circular(16),
        side: BorderSide(color: OnlyShroomsTheme.moss.withValues(alpha: 0.25)),
      ),
      child: Padding(
        padding: const EdgeInsets.fromLTRB(16, 12, 16, 12),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Text(
              day.date,
              style: Theme.of(context).textTheme.titleMedium?.copyWith(
                color: OnlyShroomsTheme.bark,
                fontWeight: FontWeight.w700,
              ),
            ),
            const SizedBox(height: 8),
            for (final source in day.files)
              ListTile(
                contentPadding: EdgeInsets.zero,
                title: Text(_label(source)),
                trailing: Wrap(
                  spacing: 8,
                  children: [
                    TextButton(
                      onPressed: () => context.push(
                        '/zarzadzanie/logi/$year/$month/$dayOfMonth/$source',
                      ),
                      child: const Text('Podgląd'),
                    ),
                    TextButton(
                      onPressed: () => _download(
                        context,
                        ref,
                        year: year,
                        month: month,
                        day: dayOfMonth,
                        source: source,
                      ),
                      child: const Text('Pobierz'),
                    ),
                  ],
                ),
              ),
          ],
        ),
      ),
    );
  }

  String _label(String source) => switch (source) {
    'front' => 'front.log',
    'back' => 'back.log',
    'database' => 'database.log',
    _ => source,
  };

  Future<void> _download(
    BuildContext context,
    WidgetRef ref, {
    required String year,
    required String month,
    required String day,
    required String source,
  }) async {
    try {
      final bytes = await ref.read(logsRepositoryProvider).download(
            year: year,
            month: month,
            day: day,
            source: source,
          );
      downloadBytes(bytes, '$year-$month-$day-$source.log');
    } catch (error) {
      if (!context.mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(
          content: Text(
            formatUserFacingError(error, prefix: 'Nie udało się pobrać logu.'),
          ),
        ),
      );
    }
  }
}
