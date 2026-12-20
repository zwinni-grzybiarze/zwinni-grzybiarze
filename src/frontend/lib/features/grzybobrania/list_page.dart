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
    final hasActiveFilters =
        ctrl.selectedStatuses.length !=
            GrzybobranieStatus.defaultListFilters.length ||
        ctrl.selectedStatuses.any((s) => s.isArchived);

    final showPager =
        !ctrl.loading &&
        ctrl.error == null &&
        ctrl.selectedStatuses.isNotEmpty &&
        page != null &&
        page.content.isNotEmpty;

    final addButton = compact
        ? SizedBox(
            width: 56,
            height: 56,
            child: IconButton.filled(
              tooltip: 'Nowe grzybobranie',
              onPressed: () => context.push('/grzybobrania/new'),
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
              onPressed: () => context.push('/grzybobrania/new'),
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
              label: const Text('Nowe grzybobranie'),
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
                menuChildren: const [_GrzybobraniaFiltersMenu()],
                builder: (context, menuController, child) => FilterWellButton(
                  tooltip: 'Filtry grzybobrań',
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
            else if (ctrl.selectedStatuses.isEmpty)
              const Expanded(
                child: EmptyForestMessage(
                  'Wybierz status',
                  icon: Icons.filter_alt_off_outlined,
                ),
              )
            else if (page == null || page.content.isEmpty)
              const Expanded(
                child: EmptyForestMessage(
                  'Brak grzybobrań',
                  icon: Icons.forest_outlined,
                ),
              )
            else
              Expanded(
                child: ListView.separated(
                  padding: const EdgeInsets.only(bottom: 4),
                  itemCount: page.content.length,
                  separatorBuilder: (context, index) =>
                      SizedBox(height: compact ? 8 : 10),
                  itemBuilder: (context, i) => _GrzybobranieTile(
                    item: page.content[i],
                    compact: compact,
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
                          .read(grzybobraniaControllerProvider.notifier)
                          .loadList(page: page.number - 1),
                      onNext: () => ref
                          .read(grzybobraniaControllerProvider.notifier)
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
    final metaStyle = Theme.of(context).textTheme.bodySmall?.copyWith(
      color: OnlyShroomsTheme.bark.withValues(alpha: 0.72),
    );
    final iconColor = OnlyShroomsTheme.moss.withValues(alpha: 0.8);

    return ForestListCard(
      accent: status == null ? null : grzybobranieStatusColor(status),
      onTap: () => context.push('/grzybobrania/${item.id}'),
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
                  if (item.lokalizacja != null &&
                      item.lokalizacja!.isNotEmpty) ...[
                    const SizedBox(height: 5),
                    Row(
                      children: [
                        Icon(Icons.place_outlined, size: 15, color: iconColor),
                        const SizedBox(width: 5),
                        Expanded(
                          child: Text(
                            item.lokalizacja!,
                            maxLines: 1,
                            overflow: TextOverflow.ellipsis,
                            style: Theme.of(context).textTheme.bodyMedium
                                ?.copyWith(
                                  color: OnlyShroomsTheme.bark.withValues(
                                    alpha: 0.82,
                                  ),
                                ),
                          ),
                        ),
                      ],
                    ),
                  ],
                  if (item.dataOd != null || item.dataDo != null) ...[
                    const SizedBox(height: 4),
                    Row(
                      children: [
                        Icon(
                          Icons.calendar_today_outlined,
                          size: 13,
                          color: iconColor,
                        ),
                        const SizedBox(width: 6),
                        Expanded(
                          child: Text(
                            '${item.dataOd ?? '?'} → ${item.dataDo ?? '?'}',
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
                color: grzybobranieStatusColor(status),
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
