import 'dart:async';

import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:onlyshrooms/app_theme.dart';
import 'package:onlyshrooms/core/navigation.dart';
import 'package:onlyshrooms/core/responsive.dart';
import 'package:onlyshrooms/domain/grzybobranie.dart';
import 'package:onlyshrooms/domain/grzybiarz.dart';
import 'package:onlyshrooms/domain/status_zadania.dart';
import 'package:onlyshrooms/domain/zadanie.dart';
import 'package:onlyshrooms/features/grzybobrania/grzybobrania_controller.dart';
import 'package:onlyshrooms/features/grzybiarze/grzybiarze_controller.dart';
import 'package:onlyshrooms/features/zadania/zadania_controller.dart';

class GrzybobranieDetailPage extends ConsumerStatefulWidget {
  const GrzybobranieDetailPage({
    super.key,
    required this.id,
    this.initialTab = 0,
  });

  final String id;
  final int initialTab;

  @override
  ConsumerState<GrzybobranieDetailPage> createState() =>
      _GrzybobranieDetailPageState();
}

class _GrzybobranieDetailPageState extends ConsumerState<GrzybobranieDetailPage>
    with SingleTickerProviderStateMixin {
  late final TabController _tabs;
  final _zadaniaTabKey = GlobalKey<_ZadaniaTabState>();

  @override
  void initState() {
    super.initState();
    _tabs = TabController(
      length: 3,
      initialIndex: widget.initialTab,
      vsync: this,
    );
    WidgetsBinding.instance.addPostFrameCallback((_) {
      ref.read(grzybobraniaControllerProvider.notifier).loadDetail(widget.id);
    });
  }

  @override
  void dispose() {
    _tabs.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    final ctrl = ref.watch(grzybobraniaControllerProvider);
    final g = ctrl.selected;
    final compact = context.isCompact;

    return Scaffold(
      appBar: AppBar(
        backgroundColor: OnlyShroomsTheme.forest,
        foregroundColor: Colors.white,
        elevation: 0,
        scrolledUnderElevation: 0,
        surfaceTintColor: Colors.transparent,
        shadowColor: Colors.transparent,
        toolbarHeight: kToolbarHeight,
        leading: BackButton(onPressed: () => popOrGo(context, '/')),
        title: Text(
          g?.nazwa != null ? 'Grzybobranie „${g!.nazwa}”' : 'Grzybobranie',
          maxLines: 1,
          overflow: TextOverflow.ellipsis,
        ),
        actions: [
          if (g != null && !g.isArchived) ...[
            IconButton(
              tooltip: 'Edytuj',
              onPressed: () => context.push('/grzybobrania/${g.id}/edit'),
              icon: const Icon(Icons.edit),
            ),
            IconButton(
              tooltip: 'Usuń',
              onPressed: () => _confirmDelete(g),
              icon: const Icon(Icons.delete_outline),
            ),
          ],
        ],
        bottom: TabBar(
          controller: _tabs,
          labelColor: Colors.white,
          unselectedLabelColor: Colors.white70,
          indicatorColor: OnlyShroomsTheme.cream,
          indicatorWeight: 2,
          dividerColor: Colors.transparent,
          labelStyle: TextStyle(
            fontWeight: FontWeight.w600,
            fontSize: compact ? 12 : 14,
          ),
          unselectedLabelStyle: TextStyle(fontSize: compact ? 12 : 14),
          tabs: compact
              ? const [
                  Tab(
                    height: 44,
                    icon: Icon(Icons.info_outline, size: 20),
                    text: 'Info',
                  ),
                  Tab(
                    height: 44,
                    icon: Icon(Icons.checklist, size: 20),
                    text: 'Zadania',
                  ),
                  Tab(
                    height: 44,
                    icon: Icon(Icons.group, size: 20),
                    text: 'Ekipa',
                  ),
                ]
              : const [
                  Tab(height: 30, text: 'Szczegóły'),
                  Tab(height: 30, text: 'Zadania'),
                  Tab(height: 30, text: 'Członkowie'),
                ],
        ),
      ),
      floatingActionButton: g == null || g.isArchived
          ? null
          : AnimatedBuilder(
              animation: _tabs,
              builder: (context, child) {
                if (_tabs.index == 1) {
                  return compact
                      ? FloatingActionButton(
                          onPressed: () => _addZadanie(g.id),
                          tooltip: 'Dodaj zadanie',
                          child: const Icon(Icons.add),
                        )
                      : FloatingActionButton.extended(
                          onPressed: () => _addZadanie(g.id),
                          icon: const Icon(Icons.add),
                          label: const Text('Dodaj zadanie'),
                        );
                }
                if (_tabs.index == 2) {
                  return compact
                      ? FloatingActionButton(
                          onPressed: () => _addMember(g.id),
                          tooltip: 'Dodaj członka',
                          child: const Icon(Icons.person_add),
                        )
                      : FloatingActionButton.extended(
                          onPressed: () => _addMember(g.id),
                          icon: const Icon(Icons.person_add),
                          label: const Text('Dodaj członka'),
                        );
                }
                return const SizedBox.shrink();
              },
            ),
      body: ctrl.detailLoading
          ? const Center(child: CircularProgressIndicator())
          : g == null
          ? const Center(child: Text('Nie znaleziono'))
          : TabBarView(
              controller: _tabs,
              children: [
                _OverviewTab(itemId: g.id),
                _ZadaniaTab(key: _zadaniaTabKey, grzybobranieId: g.id),
                _MembersTab(grzybobranieId: g.id),
              ],
            ),
    );
  }

  Future<void> _addZadanie(String grzybobranieId) async {
    final uri = Uri(
      path: '/zadania/new',
      queryParameters: {
        'grzybobranieId': grzybobranieId,
        'returnToGrzybobranieId': grzybobranieId,
      },
    );
    await context.push(uri.toString());
    final tabState = _zadaniaTabKey.currentState;
    if (mounted && _tabs.index == 1 && tabState != null) {
      await tabState._loadZadania();
    }
  }

  Future<void> _addMember(String grzybobranieId) async {
    final existingIds = {
      for (final member
          in ref.read(grzybobraniaControllerProvider).selected?.czlonkowie ??
              const <Grzybiarz>[])
        member.id,
    };
    List<Grzybiarz> candidates;
    try {
      final users = await ref.read(grzybiarzRepositoryProvider).list();
      candidates = users.where((user) => !existingIds.contains(user.id)).toList()
        ..sort((a, b) => a.displayName.compareTo(b.displayName));
    } catch (e) {
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(content: Text('Nie udało się wczytać użytkowników: $e')),
      );
      return;
    }
    if (!mounted) return;
    if (candidates.isEmpty) {
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(content: Text('Wszyscy użytkownicy są już członkami.')),
      );
      return;
    }

    String? selectedId = candidates.first.id;
    final ok = await showDialog<bool>(
      context: context,
      builder: (ctx) => StatefulBuilder(
        builder: (ctx, setDialogState) => AlertDialog(
          title: const Text('Dodaj członka'),
          content: DropdownButtonFormField<String>(
            // ignore: deprecated_member_use
            value: selectedId,
            isExpanded: true,
            decoration: const InputDecoration(labelText: 'Użytkownik'),
            items: candidates
                .map(
                  (user) => DropdownMenuItem<String>(
                    value: user.id,
                    child: Text(
                      user.displayName,
                      overflow: TextOverflow.ellipsis,
                    ),
                  ),
                )
                .toList(),
            onChanged: (value) => setDialogState(() => selectedId = value),
          ),
          actions: [
            TextButton(
              onPressed: () => Navigator.pop(ctx, false),
              child: const Text('Anuluj'),
            ),
            FilledButton(
              onPressed: selectedId == null
                  ? null
                  : () => Navigator.pop(ctx, true),
              child: const Text('Dodaj'),
            ),
          ],
        ),
      ),
    );
    if (ok != true || !mounted || selectedId == null) return;
    final member = candidates.firstWhere((user) => user.id == selectedId);
    await ref
        .read(grzybobraniaControllerProvider.notifier)
        .addMember(grzybobranieId, member);
  }

  Future<void> _confirmDelete(Grzybobranie g) async {
    final ok = await showDialog<bool>(
      context: context,
      builder: (ctx) => AlertDialog(
        title: const Text('Usuń grzybobranie'),
        content: Text(
          'Usunąć „${g.nazwa}”? Grzybobranie zostanie zarchiwizowane i domyślnie nie będzie widoczne na liście.',
        ),
        actions: [
          TextButton(
            onPressed: () => Navigator.pop(ctx, false),
            child: const Text('Anuluj'),
          ),
          FilledButton(
            onPressed: () => Navigator.pop(ctx, true),
            child: const Text('Usuń'),
          ),
        ],
      ),
    );
    if (ok != true || !mounted) return;

    try {
      await ref.read(grzybobraniaControllerProvider.notifier).remove(g.id);
      if (!mounted) return;
      context.go('/');
    } catch (e) {
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(content: Text('Nie udało się zarchiwizować: $e')),
      );
    }
  }
}

class _OverviewTab extends ConsumerWidget {
  const _OverviewTab({required this.itemId});

  final String itemId;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final g = ref.watch(grzybobraniaControllerProvider).selected;
    if (g == null || g.id != itemId) {
      return const SizedBox.shrink();
    }
    final compact = context.isCompact;

    return AdaptivePage(
      child: SingleChildScrollView(
        child: Container(
          padding: context.pagePadding,
          decoration: BoxDecoration(
            color: OnlyShroomsTheme.detailPanelBackground,
            borderRadius: BorderRadius.circular(16),
          ),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.stretch,
            children: [
              if (compact) ...[
                _stackRow('Status', g.status?.label ?? '—'),
                _stackRow('Lokalizacja', g.lokalizacja ?? '—'),
                _stackRow('Okres', '${g.dataOd ?? '?'} → ${g.dataDo ?? '?'}'),
              ] else ...[
                _row('Status', g.status?.label ?? '—'),
                _row('Lokalizacja', g.lokalizacja ?? '—'),
                _row('Okres', '${g.dataOd ?? '?'} → ${g.dataDo ?? '?'}'),
              ],
              const SizedBox(height: 12),
              Text('Opis', style: Theme.of(context).textTheme.titleMedium),
              const SizedBox(height: 4),
              Text(g.opis?.isNotEmpty == true ? g.opis! : 'Brak opisu'),
            ],
          ),
        ),
      ),
    );
  }

  Widget _row(String label, String value) {
    return Padding(
      padding: const EdgeInsets.only(bottom: 8),
      child: Row(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          SizedBox(
            width: 120,
            child: Text(
              label,
              style: const TextStyle(fontWeight: FontWeight.w600),
            ),
          ),
          Expanded(child: Text(value)),
        ],
      ),
    );
  }

  Widget _stackRow(String label, String value) {
    return Padding(
      padding: const EdgeInsets.only(bottom: 12),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Text(label, style: const TextStyle(fontWeight: FontWeight.w600)),
          const SizedBox(height: 2),
          Text(value),
        ],
      ),
    );
  }
}

class _ZadaniaTab extends ConsumerStatefulWidget {
  const _ZadaniaTab({super.key, required this.grzybobranieId});

  final String grzybobranieId;

  @override
  ConsumerState<_ZadaniaTab> createState() => _ZadaniaTabState();
}

class _ZadaniaTabState extends ConsumerState<_ZadaniaTab> {
  List<Zadanie> _zadania = const [];
  final Map<String, String> _userNames = {};
  Object? _error;
  bool _loading = true;

  @override
  void initState() {
    super.initState();
    WidgetsBinding.instance.addPostFrameCallback((_) {
      if (mounted) {
        unawaited(_loadUserNames());
        unawaited(_loadZadania());
      }
    });
  }

  Future<void> _loadUserNames() async {
    try {
      final users = await ref.read(grzybiarzRepositoryProvider).list();
      if (!mounted) return;
      setState(() {
        _userNames
          ..clear()
          ..addEntries(
            users.map((user) => MapEntry(user.id, user.displayName)),
          );
      });
    } catch (_) {
      // Assignee labels fall back to id below.
    }
  }

  Future<void> _loadZadania() async {
    setState(() {
      _loading = true;
      _error = null;
    });
    try {
      final repository = ref.read(zadanieRepositoryProvider);
      final result = <Zadanie>[];
      var page = 0;
      while (true) {
        final response = await repository.list(
          page: page,
          size: 100,
          assignedToMe: false,
          createdByMe: false,
          statuses: Set.of(ZadanieStatus.values),
        );
        result.addAll(response.content);
        if (!response.hasNext) break;
        page = response.number + 1;
      }
      if (!mounted) return;
      setState(() {
        _zadania = result
            .where((zadanie) => zadanie.grzybobranieId == widget.grzybobranieId)
            .toList();
        _loading = false;
      });
    } catch (error) {
      if (!mounted) return;
      setState(() {
        _error = error;
        _loading = false;
      });
    }
  }

  String _assigneeLabel(Zadanie zadanie) {
    final id = zadanie.assignedToId;
    if (id == null || id.isEmpty) return 'Nieprzypisane';
    return _userNames[id] ?? 'id: $id';
  }

  @override
  Widget build(BuildContext context) {
    return AdaptivePage(
      padding: EdgeInsets.zero,
      child: Column(
        children: [
          Expanded(
            child: _loading
                ? const Center(child: CircularProgressIndicator())
                : _error != null
                ? Center(
                    child: Column(
                      mainAxisSize: MainAxisSize.min,
                      children: [
                        Text('Nie udało się wczytać zadań: $_error'),
                        const SizedBox(height: 8),
                        OutlinedButton(
                          onPressed: _loadZadania,
                          child: const Text('Spróbuj ponownie'),
                        ),
                      ],
                    ),
                  )
                : _zadania.isEmpty
                ? const Center(
                    child: Text(
                      'Brak zadań',
                      style: TextStyle(color: OnlyShroomsTheme.cream),
                    ),
                  )
                : ListView.separated(
                    padding: context.pagePadding.copyWith(
                      top: context.isCompact ? 12 : 16,
                    ),
                    itemCount: _zadania.length,
                    separatorBuilder: (context, index) =>
                        const SizedBox(height: 6),
                    itemBuilder: (context, index) {
                      final zadanie = _zadania[index];
                      final status = zadanie.status?.label ?? 'Bez statusu';
                      return Card(
                        child: ListTile(
                          title: Text(zadanie.nazwa),
                          subtitle: Text(
                            '$status · ${_assigneeLabel(zadanie)}',
                          ),
                          trailing: const Icon(Icons.chevron_right),
                          onTap: () async {
                            final returnTo = Uri(
                              path: '/grzybobrania/${widget.grzybobranieId}',
                              queryParameters: {'tab': 'zadania'},
                            ).toString();
                            final taskLocation = Uri(
                              path: '/zadania/${zadanie.id}',
                              queryParameters: {'returnTo': returnTo},
                            );
                            await context.push(taskLocation.toString());
                            if (mounted) await _loadZadania();
                          },
                        ),
                      );
                    },
                  ),
          ),
        ],
      ),
    );
  }
}

class _MembersTab extends ConsumerWidget {
  const _MembersTab({required this.grzybobranieId});

  final String grzybobranieId;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final ctrl = ref.watch(grzybobraniaControllerProvider);
    final members = ctrl.selected?.czlonkowie ?? const [];
    final readOnly = ctrl.selected?.isArchived == true;
    final compact = context.isCompact;

    return AdaptivePage(
      padding: EdgeInsets.zero,
      child: members.isEmpty
          ? const Center(
              child: Text(
                'Brak członków',
                style: TextStyle(color: OnlyShroomsTheme.cream),
              ),
            )
          : ListView.separated(
              padding: context.pagePadding,
              itemCount: members.length,
              separatorBuilder: (context, index) => const SizedBox(height: 6),
              itemBuilder: (context, i) {
                final m = members[i];
                return Card(
                  child: ListTile(
                    contentPadding: EdgeInsets.symmetric(
                      horizontal: compact ? 12 : 16,
                      vertical: 4,
                    ),
                    leading: CircleAvatar(
                      child: Text(m.imie.isNotEmpty ? m.imie[0] : '?'),
                    ),
                    title: Text(m.displayName),
                    subtitle: Text(m.email ?? 'id: ${m.id}'),
                    trailing: readOnly
                        ? null
                        : IconButton(
                            icon: const Icon(Icons.person_remove_outlined),
                            onPressed: () => ref
                                .read(grzybobraniaControllerProvider.notifier)
                                .removeMember(grzybobranieId, m.id),
                          ),
                  ),
                );
              },
            ),
    );
  }
}
