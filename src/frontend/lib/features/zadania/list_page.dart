import 'dart:async';

import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:onlyshrooms/app_theme.dart';
import 'package:onlyshrooms/core/responsive.dart';
import 'package:onlyshrooms/domain/zadanie.dart';
import 'package:onlyshrooms/domain/status_zadania.dart';
import 'package:onlyshrooms/features/auth/auth_controller.dart';
import 'package:onlyshrooms/features/grzybiarze/grzybiarze_controller.dart';
import 'package:onlyshrooms/features/zadania/zadania_controller.dart';
import 'package:onlyshrooms/ui/forest_chrome.dart';

class ZadaniaListPage extends ConsumerStatefulWidget {
  const ZadaniaListPage({super.key});

  @override
  ConsumerState<ZadaniaListPage> createState() => _ZadaniaListPageState();
}

class _ZadaniaListPageState extends ConsumerState<ZadaniaListPage> {
  final _searchCtrl = TextEditingController();
  final Map<String, String> _userNames = {};
  Object? _userNamesError;

  @override
  void initState() {
    super.initState();
    WidgetsBinding.instance.addPostFrameCallback((_) {
      ref.read(zadaniaControllerProvider.notifier).loadList();
      final auth = ref.read(authControllerProvider);
      if (auth.ready && auth.user != null) {
        unawaited(_loadUserNames());
      }
    });
  }

  @override
  Widget build(BuildContext context) {
    ref.listen(authControllerProvider.select((a) => (a.ready, a.user?.id)), (
      previous,
      next,
    ) {
      if (next.$1 && (previous?.$1 != true || previous?.$2 != next.$2)) {
        unawaited(_loadUserNames());
      }
    });

    final ctrl = ref.watch(zadaniaControllerProvider);
    final page = ctrl.page;
    final compact = context.isCompact;
    final hasActiveFilters =
        !ctrl.assignedToMe ||
        !ctrl.createdByMe ||
        ctrl.selectedStatuses.length != 2 ||
        !ctrl.selectedStatuses.contains(ZadanieStatus.otwarte) ||
        !ctrl.selectedStatuses.contains(ZadanieStatus.zamkniete);

    final showPager =
        !ctrl.loading &&
        ctrl.error == null &&
        page != null &&
        page.content.isNotEmpty;

    final addButton = compact
        ? SizedBox(
            width: 56,
            height: 56,
            child: IconButton.filled(
              tooltip: 'Nowe zadanie',
              onPressed: () => context.push('/zadania/new'),
              style: IconButton.styleFrom(
                padding: EdgeInsets.zero,
                minimumSize: const Size(56, 56),
                tapTargetSize: MaterialTapTargetSize.shrinkWrap,
                backgroundColor: OnlyShroomsTheme.moss,
                foregroundColor: OnlyShroomsTheme.cream,
                shape: RoundedRectangleBorder(
                  borderRadius: BorderRadius.circular(
                    OnlyShroomsTheme.radiusMd,
                  ),
                ),
              ),
              icon: const Icon(Icons.add),
            ),
          )
        : SizedBox(
            height: 56,
            child: FilledButton.icon(
              onPressed: () => context.push('/zadania/new'),
              style: FilledButton.styleFrom(
                minimumSize: const Size(0, 56),
                padding: const EdgeInsets.symmetric(horizontal: 20),
                backgroundColor: OnlyShroomsTheme.moss,
                foregroundColor: OnlyShroomsTheme.cream,
                shape: RoundedRectangleBorder(
                  borderRadius: BorderRadius.circular(
                    OnlyShroomsTheme.radiusMd,
                  ),
                ),
              ),
              icon: const Icon(Icons.add),
              label: const Text('Nowe zadanie'),
            ),
          );

    return Scaffold(
      body: AdaptivePage(
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
            SearchToolbar(
              controller: _searchCtrl,
              onSearch: _runSearch,
              compact: compact,
              filterButton: MenuAnchor(
                alignmentOffset: const Offset(0, 8),
                style: const MenuStyle(
                  minimumSize: WidgetStatePropertyAll(Size(280, 0)),
                  padding: WidgetStatePropertyAll(EdgeInsets.all(8)),
                ),
                menuChildren: const [_TaskFiltersMenu()],
                builder: (context, menuController, child) => FilterWellButton(
                  tooltip: 'Filtry zadań',
                  active: hasActiveFilters,
                  onPressed: () => menuController.isOpen
                      ? menuController.close()
                      : menuController.open(),
                ),
              ),
            ),
            SizedBox(height: compact ? 12 : 16),
            if (ctrl.loading)
              const Expanded(child: Center(child: CircularProgressIndicator()))
            else if (ctrl.error != null)
              Expanded(
                child: EmptyForestMessage(
                  ctrl.error!,
                  icon: Icons.error_outline,
                  action: OutlinedButton.icon(
                    onPressed: _runSearch,
                    icon: const Icon(Icons.refresh),
                    label: const Text('Spróbuj ponownie'),
                  ),
                ),
              )
            else if (page == null || page.content.isEmpty)
              const Expanded(
                child: EmptyForestMessage(
                  'Brak zadań',
                  icon: Icons.task_alt_outlined,
                ),
              )
            else
              Expanded(
                child: ListView.separated(
                  padding: const EdgeInsets.only(bottom: 4),
                  itemCount: page.content.length,
                  separatorBuilder: (context, index) =>
                      SizedBox(height: compact ? 8 : 10),
                  itemBuilder: (context, i) => _ZadanieTile(
                    item: page.content[i],
                    compact: compact,
                    userNames: _userNames,
                    userNamesError: _userNamesError,
                  ),
                ),
              ),
            const SizedBox(height: 12),
            Row(
              children: [
                if (showPager)
                  Expanded(
                    child: CreamPager(
                      label:
                          'Strona ${page.number + 1} / ${page.totalPages} '
                          '(${page.totalElements})',
                      hasPrevious: page.hasPrevious,
                      hasNext: page.hasNext,
                      onPrevious: () => ref
                          .read(zadaniaControllerProvider.notifier)
                          .loadList(page: page.number - 1),
                      onNext: () => ref
                          .read(zadaniaControllerProvider.notifier)
                          .loadList(page: page.number + 1),
                    ),
                  )
                else
                  const Spacer(),
                const SizedBox(width: 12),
                addButton,
              ],
            ),
          ],
        ),
      ),
    );
  }

  Future<void> _loadUserNames() async {
    final auth = ref.read(authControllerProvider);
    if (!auth.ready || auth.user == null) return;

    try {
      final users = await ref.read(grzybiarzRepositoryProvider).list();
      if (!mounted) return;
      setState(() {
        _userNames
          ..clear()
          ..addEntries(
            users.map((user) => MapEntry(user.id, user.displayName)),
          );
        _userNamesError = null;
      });
    } catch (error) {
      if (!mounted) return;
      setState(() => _userNamesError = error);
    }
  }

  @override
  void dispose() {
    _searchCtrl.dispose();
    super.dispose();
  }

  void _runSearch() {
    ref
        .read(zadaniaControllerProvider.notifier)
        .loadList(page: 0, nazwa: _searchCtrl.text);
  }
}

class _TaskFiltersMenu extends ConsumerWidget {
  const _TaskFiltersMenu();

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final controller = ref.watch(zadaniaControllerProvider);
    final notifier = ref.read(zadaniaControllerProvider.notifier);

    return Column(
      mainAxisSize: MainAxisSize.min,
      children: [
        CheckboxListTile(
          dense: true,
          contentPadding: EdgeInsets.zero,
          title: const Text('Przypisane do mnie'),
          value: controller.assignedToMe,
          onChanged: (value) => notifier.toggleAssignedFilter(value ?? false),
        ),
        CheckboxListTile(
          dense: true,
          contentPadding: EdgeInsets.zero,
          title: const Text('Utworzone przeze mnie'),
          value: controller.createdByMe,
          onChanged: (value) => notifier.toggleCreatedFilter(value ?? false),
        ),
        const Divider(),
        for (final status in ZadanieStatus.values)
          CheckboxListTile(
            dense: true,
            contentPadding: EdgeInsets.zero,
            title: Text(status.label),
            value: controller.selectedStatuses.contains(status),
            onChanged: (_) => notifier.toggleStatusFilter(status),
          ),
      ],
    );
  }
}

class _ZadanieTile extends StatelessWidget {
  const _ZadanieTile({
    required this.item,
    required this.compact,
    required this.userNames,
    required this.userNamesError,
  });

  final Zadanie item;
  final bool compact;
  final Map<String, String> userNames;
  final Object? userNamesError;

  String _userLabel(String id) {
    final displayName = userNames[id];
    if (displayName != null) return displayName;
    return userNamesError == null
        ? 'id: $id'
        : 'id: $id (nie udało się wczytać nazwy)';
  }

  @override
  Widget build(BuildContext context) {
    final status = item.status;
    final metaStyle = Theme.of(context).textTheme.bodySmall?.copyWith(
      color: OnlyShroomsTheme.bark.withValues(alpha: 0.72),
    );
    final iconColor = OnlyShroomsTheme.moss.withValues(alpha: 0.8);

    return ForestListCard(
      accent: status == null ? null : zadanieStatusColor(status),
      onTap: () => context.push('/zadania/${item.id}'),
      child: Padding(
        padding: EdgeInsets.symmetric(
          horizontal: compact ? 12 : 16,
          vertical: compact ? 12 : 14,
        ),
        child: Row(
          crossAxisAlignment: CrossAxisAlignment.center,
          children: [
            Expanded(
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                mainAxisSize: MainAxisSize.min,
                children: [
                  Text(
                    item.nazwa,
                    maxLines: 1,
                    overflow: TextOverflow.ellipsis,
                    style: Theme.of(context).textTheme.titleMedium?.copyWith(
                      color: OnlyShroomsTheme.bark,
                      fontWeight: FontWeight.w600,
                      fontSize: compact ? 15 : 16,
                    ),
                  ),
                  if (item.opis != null && item.opis!.isNotEmpty) ...[
                    const SizedBox(height: 4),
                    Text(
                      item.opis!,
                      maxLines: compact ? 1 : 2,
                      overflow: TextOverflow.ellipsis,
                      style: Theme.of(context).textTheme.bodyMedium?.copyWith(
                        color: OnlyShroomsTheme.bark.withValues(alpha: 0.8),
                      ),
                    ),
                  ],
                  if (item.createdById != null) ...[
                    const SizedBox(height: 5),
                    Row(
                      children: [
                        Icon(Icons.person_outline, size: 14, color: iconColor),
                        const SizedBox(width: 5),
                        Expanded(
                          child: Text(
                            'Utworzył: ${_userLabel(item.createdById!)}',
                            maxLines: 1,
                            overflow: TextOverflow.ellipsis,
                            style: metaStyle,
                          ),
                        ),
                      ],
                    ),
                  ],
                  if (item.assignedToId != null) ...[
                    const SizedBox(height: 3),
                    Row(
                      children: [
                        Icon(
                          Icons.assignment_ind_outlined,
                          size: 14,
                          color: iconColor,
                        ),
                        const SizedBox(width: 5),
                        Expanded(
                          child: Text(
                            'Przydzielone do: ${_userLabel(item.assignedToId!)}',
                            maxLines: 1,
                            overflow: TextOverflow.ellipsis,
                            style: metaStyle,
                          ),
                        ),
                      ],
                    ),
                  ],
                ],
              ),
            ),
            if (status != null) ...[
              const SizedBox(width: 12),
              StatusPill(
                label: compact ? _shortStatus(status) : status.label,
                color: zadanieStatusColor(status),
              ),
            ],
            const SizedBox(width: 4),
            Icon(
              Icons.chevron_right,
              color: OnlyShroomsTheme.bark.withValues(alpha: 0.4),
            ),
          ],
        ),
      ),
    );
  }

  String _shortStatus(ZadanieStatus status) {
    switch (status) {
      case ZadanieStatus.otwarte:
        return 'Otw.';
      case ZadanieStatus.zamkniete:
        return 'Zamk.';
      case ZadanieStatus.zarchiwizowane:
        return 'Zarch.';
    }
  }
}
