import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:onlyshrooms/app_theme.dart';
import 'package:onlyshrooms/core/responsive.dart';
import 'package:onlyshrooms/domain/zadanie.dart';
import 'package:onlyshrooms/domain/status_zadania.dart';
import 'package:onlyshrooms/features/zadania/zadania_controller.dart';

class ZadaniaListPage extends ConsumerStatefulWidget {
  const ZadaniaListPage({super.key});

  @override
  ConsumerState<ZadaniaListPage> createState() => _ZadaniaListPageState();
}

class _ZadaniaListPageState extends ConsumerState<ZadaniaListPage> {
  static const _filterButtonWidth = 48.0;
  static const _searchButtonWidth = 96.0;

  final _searchCtrl = TextEditingController();

  @override
  void initState() {
    super.initState();
    WidgetsBinding.instance.addPostFrameCallback((_) {
      ref.read(zadaniaControllerProvider.notifier).loadList();
    });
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

  @override
  Widget build(BuildContext context) {
    final ctrl = ref.watch(zadaniaControllerProvider);
    final page = ctrl.page;
    final compact = context.isCompact;
    final searchButtonWidth = compact ? 48.0 : _searchButtonWidth;

    return Scaffold(
      floatingActionButton: compact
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
      body: AdaptivePage(
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
            Row(
              children: [
                Expanded(
                  child: TextField(
                    controller: _searchCtrl,
                    decoration: InputDecoration(
                      hintText: 'Szukaj po nazwie…',
                      prefixIcon: const Icon(Icons.search),
                      isDense: compact,
                    ),
                    textInputAction: TextInputAction.search,
                    onSubmitted: (_) => _runSearch(),
                  ),
                ),
                const SizedBox(width: 8),
                MenuAnchor(
                  alignmentOffset: const Offset(0, 8),
                  style: const MenuStyle(
                    minimumSize: WidgetStatePropertyAll(Size(280, 0)),
                    padding: WidgetStatePropertyAll(EdgeInsets.all(8)),
                  ),
                  menuChildren: const [_TaskFiltersMenu()],
                  builder: (context, menuController, child) => SizedBox(
                    width: _filterButtonWidth,
                    child: IconButton(
                      tooltip: 'Filtry zadań',
                      color: OnlyShroomsTheme.cream,
                      onPressed: () => menuController.isOpen
                          ? menuController.close()
                          : menuController.open(),
                      icon: const Icon(Icons.filter_list),
                    ),
                  ),
                ),
                const SizedBox(width: 8),
                if (compact)
                  SizedBox(
                    width: searchButtonWidth,
                    child: FilledButton(
                      onPressed: _runSearch,
                      style: FilledButton.styleFrom(
                        minimumSize: const Size(48, 48),
                        padding: EdgeInsets.zero,
                      ),
                      child: const Icon(Icons.search),
                    ),
                  )
                else
                  SizedBox(
                    width: searchButtonWidth,
                    child: FilledButton(
                      onPressed: _runSearch,
                      child: const Text('Szukaj'),
                    ),
                  ),
              ],
            ),
            SizedBox(height: compact ? 12 : 16),
            if (ctrl.loading)
              const Expanded(child: Center(child: CircularProgressIndicator()))
            else if (ctrl.error != null)
              Expanded(child: Center(child: Text(ctrl.error!)))
            else if (page == null || page.content.isEmpty)
              const Expanded(
                child: Center(
                  child: Text(
                    'Brak zadań',
                    style: TextStyle(color: OnlyShroomsTheme.cream),
                  ),
                ),
              )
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
                            ),
                          ),
                        );
                      },
                    );
                  },
                ),
              ),
              const SizedBox(height: 8),
              Wrap(
                alignment: WrapAlignment.spaceBetween,
                crossAxisAlignment: WrapCrossAlignment.center,
                spacing: 8,
                runSpacing: 4,
                children: [
                  Text(
                    'Strona ${page.number + 1} / ${page.totalPages} '
                    '(${page.totalElements})',
                    style: Theme.of(context).textTheme.bodySmall?.copyWith(
                      color: OnlyShroomsTheme.cream,
                    ),
                  ),
                  Row(
                    mainAxisSize: MainAxisSize.min,
                    children: [
                      IconButton(
                        style: IconButton.styleFrom(
                          foregroundColor: OnlyShroomsTheme.cream,
                          disabledForegroundColor: OnlyShroomsTheme.cream
                              .withValues(alpha: 0.5),
                        ),
                        onPressed: page.hasPrevious
                            ? () => ref
                                  .read(zadaniaControllerProvider.notifier)
                                  .loadList(page: page.number - 1)
                            : null,
                        icon: const Icon(Icons.chevron_left),
                      ),
                      IconButton(
                        style: IconButton.styleFrom(
                          foregroundColor: OnlyShroomsTheme.cream,
                          disabledForegroundColor: OnlyShroomsTheme.cream
                              .withValues(alpha: 0.5),
                        ),
                        onPressed: page.hasNext
                            ? () => ref
                                  .read(zadaniaControllerProvider.notifier)
                                  .loadList(page: page.number + 1)
                            : null,
                        icon: const Icon(Icons.chevron_right),
                      ),
                    ],
                  ),
                ],
              ),
            ],
          ],
        ),
      ),
    );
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
  const _ZadanieTile({required this.item, required this.compact});

  final Zadanie item;
  final bool compact;

  @override
  Widget build(BuildContext context) {
    final status = item.status;
    return Card(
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
                'Utworzył: ${item.createdById}',
                style: Theme.of(context).textTheme.bodySmall,
              ),
            if (item.assignedToId != null)
              Text(
                'Przydzielone do: ${item.assignedToId}',
                style: Theme.of(context).textTheme.bodySmall,
              ),
          ],
        ),
        isThreeLine: !compact && item.opis != null,
        trailing: status == null
            ? null
            : Chip(
                label: Text(
                  compact ? _shortStatus(status) : status.label,
                  style: const TextStyle(fontSize: 12),
                ),
                visualDensity: VisualDensity.compact,
                padding: compact ? EdgeInsets.zero : null,
                backgroundColor: _statusColor(status).withValues(alpha: 0.15),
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

  Color _statusColor(ZadanieStatus status) {
    switch (status) {
      case ZadanieStatus.otwarte:
        return Colors.green;
      case ZadanieStatus.zamkniete:
        return Colors.orange;
      case ZadanieStatus.zarchiwizowane:
        return Colors.grey;
    }
  }
}
