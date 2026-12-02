import 'package:material_ui/material_ui.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:onlyshrooms/app_theme.dart';
import 'package:onlyshrooms/core/responsive.dart';
import 'package:onlyshrooms/domain/grzybobranie.dart';
import 'package:onlyshrooms/domain/status.dart';
import 'package:onlyshrooms/features/grzybobrania/grzybobrania_controller.dart';

class GrzybobraniaListPage extends ConsumerStatefulWidget {
  const GrzybobraniaListPage({super.key});

  @override
  ConsumerState<GrzybobraniaListPage> createState() =>
      _GrzybobraniaListPageState();
}

class _GrzybobraniaListPageState extends ConsumerState<GrzybobraniaListPage> {
  static const _filterButtonWidth = 48.0;
  static const _searchButtonWidth = 96.0;

  final _searchCtrl = TextEditingController();

  @override
  void initState() {
    super.initState();
    WidgetsBinding.instance.addPostFrameCallback((_) {
      ref.read(grzybobraniaControllerProvider.notifier).loadList();
    });
  }

  @override
  void dispose() {
    _searchCtrl.dispose();
    super.dispose();
  }

  void _runSearch() {
    ref
        .read(grzybobraniaControllerProvider.notifier)
        .loadList(page: 0, nazwa: _searchCtrl.text);
  }

  @override
  Widget build(BuildContext context) {
    final ctrl = ref.watch(grzybobraniaControllerProvider);
    final page = ctrl.page;
    final compact = context.isCompact;
    final searchButtonWidth = compact ? 48.0 : _searchButtonWidth;

    return Scaffold(
      floatingActionButton: compact
          ? FloatingActionButton(
              onPressed: () => context.push('/grzybobrania/new'),
              tooltip: 'Nowe grzybobranie',
              child: const Icon(Icons.add),
            )
          : FloatingActionButton.extended(
              onPressed: () => context.push('/grzybobrania/new'),
              icon: const Icon(Icons.add),
              label: const Text('Nowe grzybobranie'),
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
                  menuChildren: const [_GrzybobraniaFiltersMenu()],
                  builder: (context, menuController, child) => SizedBox(
                    width: _filterButtonWidth,
                    child: IconButton(
                      tooltip: 'Filtry grzybobrań',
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
            else if (ctrl.selectedStatuses.isEmpty)
              const Expanded(
                child: Center(
                  child: Text(
                    'Wybierz status',
                    style: TextStyle(color: OnlyShroomsTheme.cream),
                  ),
                ),
              )
            else if (page == null || page.content.isEmpty)
              const Expanded(
                child: Center(
                  child: Text(
                    'Brak grzybobrań',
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
                            child: _GrzybobranieTile(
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
                                  .read(grzybobraniaControllerProvider.notifier)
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
                                  .read(grzybobraniaControllerProvider.notifier)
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

class _GrzybobraniaFiltersMenu extends ConsumerWidget {
  const _GrzybobraniaFiltersMenu();

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final controller = ref.watch(grzybobraniaControllerProvider);
    final notifier = ref.read(grzybobraniaControllerProvider.notifier);

    return Column(
      mainAxisSize: MainAxisSize.min,
      children: [
        const Padding(
          padding: EdgeInsets.fromLTRB(8, 4, 8, 8),
          child: Align(
            alignment: Alignment.centerLeft,
            child: Text(
              'Filtruj statusy',
              style: TextStyle(fontWeight: FontWeight.w700),
            ),
          ),
        ),
        for (final status in GrzybobranieStatus.values)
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

class _GrzybobranieTile extends StatelessWidget {
  const _GrzybobranieTile({required this.item, required this.compact});

  final Grzybobranie item;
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
            if (item.lokalizacja != null) Text(item.lokalizacja!),
            if (item.dataOd != null || item.dataDo != null)
              Text(
                '${item.dataOd ?? '?'} → ${item.dataDo ?? '?'}',
                style: Theme.of(context).textTheme.bodySmall,
              ),
          ],
        ),
        isThreeLine:
            !compact &&
            item.lokalizacja != null &&
            (item.dataOd != null || item.dataDo != null),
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
        onTap: () => context.push('/grzybobrania/${item.id}'),
      ),
    );
  }

  Color _statusColor(GrzybobranieStatus status) {
    switch (status) {
      case GrzybobranieStatus.planowane:
        return Colors.blue;
      case GrzybobranieStatus.odroczone:
        return Colors.orange;
      case GrzybobranieStatus.wToku:
        return Colors.green;
      case GrzybobranieStatus.zakonczone:
        return Colors.grey;
      case GrzybobranieStatus.zarchiwizowane:
        return Colors.blueGrey;
    }
  }
}

String _shortStatus(GrzybobranieStatus status) {
  switch (status) {
    case GrzybobranieStatus.planowane:
      return 'Plan.';
    case GrzybobranieStatus.odroczone:
      return 'Odr.';
    case GrzybobranieStatus.wToku:
      return 'W toku';
    case GrzybobranieStatus.zakonczone:
      return 'Koniec';
    case GrzybobranieStatus.zarchiwizowane:
      return 'Arch.';
  }
}
