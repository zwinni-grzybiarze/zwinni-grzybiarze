import 'dart:async';

import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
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
  static const _filterButtonWidth = 48.0;
  static const _searchButtonWidth = 96.0;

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
    final searchButtonWidth = compact ? 48.0 : _searchButtonWidth;

    return Scaffold(
      floatingActionButton: ColumnFab(
        child: compact
            ? FloatingActionButton(
                onPressed: () => context.push('/zadania/new'),
                tooltip: 'Nowe zadanie',
                child: const Icon(Icons.add),
              )
            : FloatingActionButton.extended(
                onPressed: () => context.push('/zadania/new'),
                icon: const Icon(Icons.add),
                label: const Text('Nowe zadanie'),
              ),
      ),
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
              Expanded(child: EmptyForestMessage(ctrl.error!))
            else if (page == null || page.content.isEmpty)
              const Expanded(child: EmptyForestMessage('Brak zadań'))
            else ...[
              Expanded(
                child: LayoutBuilder(
                  builder: (context, constraints) {
                    final tileWidth =
                        (constraints.maxWidth -
                                8 -
                                _filterButtonWidth -
                                8 -
                                searchButtonWidth)
                            .clamp(0.0, constraints.maxWidth);
                    return ListView.separated(
                      itemCount: page.content.length,
                      separatorBuilder: (context, index) =>
                          SizedBox(height: compact ? 6 : 8),
                      itemBuilder: (context, i) {
                        return Align(
                          alignment: Alignment.centerLeft,
                          child: SizedBox(
                            width: tileWidth,
                            child: _ZadanieTile(
                              item: page.content[i],
                              compact: compact,
                              userNames: _userNames,
                              userNamesError: _userNamesError,
                            ),
                          ),
                        );
                      },
                    );
                  },
                ),
              ),
              const SizedBox(height: 8),
              CreamPager(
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
            ],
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
    return ForestListCard(
      accent: status == null ? null : zadanieStatusColor(status),
      child: ListTile(
        contentPadding: EdgeInsets.symmetric(
          horizontal: compact ? 12 : 16,
          vertical: compact ? 6 : 8,
        ),
        title: Text(
          item.nazwa,
          style: TextStyle(
            fontWeight: FontWeight.w600,
            fontSize: compact ? 15 : null,
          ),
        ),
        subtitle: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            if (item.opis != null) Text(item.opis!),
            if (item.createdById != null)
              Text(
                'Utworzył: ${_userLabel(item.createdById!)}',
                style: Theme.of(context).textTheme.bodySmall,
              ),
            if (item.assignedToId != null)
              Text(
                'Przydzielone do: ${_userLabel(item.assignedToId!)}',
                style: Theme.of(context).textTheme.bodySmall,
              ),
          ],
        ),
        isThreeLine: !compact && item.opis != null,
        trailing: status == null
            ? null
            : StatusPill(
                label: compact ? _shortStatus(status) : status.label,
                color: zadanieStatusColor(status),
              ),
        onTap: () => context.push('/zadania/${item.id}'),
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
