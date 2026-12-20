import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:onlyshrooms/app_theme.dart';
import 'package:onlyshrooms/core/responsive.dart';
import 'package:onlyshrooms/domain/grzybobranie.dart';
import 'package:onlyshrooms/domain/status.dart';
import 'package:onlyshrooms/features/grzybobrania/grzybobrania_controller.dart';
import 'package:onlyshrooms/ui/forest_chrome.dart';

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
      floatingActionButton: ColumnFab(
        child: compact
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
                menuChildren: const [_GrzybobraniaFiltersMenu()],
                builder: (context, menuController, child) => FilterWellButton(
                  tooltip: 'Filtry grzybobrań',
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
            else if (ctrl.selectedStatuses.isEmpty)
              const Expanded(child: EmptyForestMessage('Wybierz status'))
            else if (page == null || page.content.isEmpty)
              const Expanded(child: EmptyForestMessage('Brak grzybobrań'))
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
              CreamPager(
                label:
                    'Strona ${page.number + 1} / ${page.totalPages} '
                    '(${page.totalElements})',
                hasPrevious: page.hasPrevious,
                hasNext: page.hasNext,
                onPrevious: () => ref
                    .read(grzybobraniaControllerProvider.notifier)
                    .loadList(page: page.number - 1),
                onNext: () => ref
                    .read(grzybobraniaControllerProvider.notifier)
                    .loadList(page: page.number + 1),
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
              style: TextStyle(
                fontWeight: FontWeight.w700,
                color: OnlyShroomsTheme.bark,
              ),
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
    return ForestListCard(
      accent: status == null ? null : grzybobranieStatusColor(status),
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
            : StatusPill(
                label: compact ? _shortStatus(status) : status.label,
                color: grzybobranieStatusColor(status),
              ),
        onTap: () => context.push('/grzybobrania/${item.id}'),
      ),
    );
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
