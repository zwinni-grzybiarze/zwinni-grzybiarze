import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:onlyshrooms/app_theme.dart';
import 'package:onlyshrooms/core/navigation.dart';
import 'package:onlyshrooms/core/responsive.dart';
import 'package:onlyshrooms/domain/grzybiarz.dart';
import 'package:onlyshrooms/features/grzybobrania/grzybobrania_controller.dart';
import 'package:onlyshrooms/features/grzybiarze/grzybiarze_controller.dart';
import 'package:onlyshrooms/features/auth/auth_controller.dart';
import 'package:onlyshrooms/features/zadania/zadania_controller.dart';
import 'package:onlyshrooms/ui/forest_chrome.dart';

class ZadanieDetailPage extends ConsumerStatefulWidget {
  const ZadanieDetailPage({super.key, required this.id, this.returnToPath});

  final String id;
  final String? returnToPath;

  @override
  ConsumerState<ZadanieDetailPage> createState() => _ZadanieDetailPageState();
}

class _ZadanieDetailPageState extends ConsumerState<ZadanieDetailPage> {
  String? _grzybobranieName;
  List<Grzybiarz> _grzybiarze = const [];
  bool _grzybobranieLoading = false;
  bool _canManage = false;
  Object? _grzybobranieError;
  Object? _grzybiarzeError;

  @override
  void initState() {
    super.initState();
    WidgetsBinding.instance.addPostFrameCallback((_) {
      _loadDetail();
    });
  }

  Future<void> _loadDetail() async {
    await ref.read(zadaniaControllerProvider.notifier).loadDetail(widget.id);
    if (!mounted) return;
    final zadanie = ref.read(zadaniaControllerProvider).selected;
    final grzybobranieId = zadanie?.grzybobranieId;
    final user = ref.read(authControllerProvider).user;
    _canManage =
        user?.isAdmin == true ||
        (grzybobranieId == null &&
            user != null &&
            zadanie?.createdById == user.id);
    try {
      _grzybiarze = await ref.read(grzybiarzRepositoryProvider).list();
    } catch (error) {
      _grzybiarzeError = error;
    }
    if (!mounted) return;
    setState(() {});
    if (zadanie?.id != widget.id || grzybobranieId == null) return;

    setState(() {
      _grzybobranieLoading = true;
      _grzybobranieError = null;
    });
    try {
      final members = await ref
          .read(grzybobranieRepositoryProvider)
          .listCzlonkowie(grzybobranieId);
      final grzybobranie = await ref
          .read(grzybobranieRepositoryProvider)
          .getById(grzybobranieId);
      if (!mounted) return;
      setState(() {
        _grzybobranieName = grzybobranie?.nazwa;
        _canManage =
            _canManage || members.any((member) => member.id == user?.id);
        _grzybobranieLoading = false;
      });
    } catch (error) {
      if (!mounted) return;
      setState(() {
        _grzybobranieError = error;
        _grzybobranieLoading = false;
      });
    }
  }

  @override
  Widget build(BuildContext context) {
    final ctrl = ref.watch(zadaniaControllerProvider);
    final z = ctrl.selected;

    return Scaffold(
      appBar: ForestAppBar(
        leading: BackButton(
          onPressed: () => popOrGo(context, widget.returnToPath ?? '/zadania'),
        ),
        title: Text(
          z?.nazwa != null ? 'Zadanie „${z!.nazwa}”' : 'Zadanie',
          maxLines: 1,
          overflow: TextOverflow.ellipsis,
        ),
        actions: [
          if (z != null && _canManage) ...[
            AppBarOutlineButton(
              label: 'Edytuj',
              icon: Icons.edit_outlined,
              compact: context.isCompact,
              onPressed: () {
                final location = Uri(
                  path: '/zadania/${z.id}/edit',
                  queryParameters: {
                    if (widget.returnToPath != null)
                      'returnTo': widget.returnToPath!,
                  },
                );
                context.push(location.toString());
              },
            ),
            const SizedBox(width: 12),
          ],
        ],
      ),
      body: ctrl.detailLoading
          ? const Center(child: CircularProgressIndicator())
          : z == null
          ? const EmptyForestMessage('Nie znaleziono')
          : _OverviewTab(
              itemId: z.id,
              grzybobranieName: _grzybobranieName,
              grzybobranieLoading: _grzybobranieLoading,
              grzybobranieError: _grzybobranieError,
              grzybiarze: _grzybiarze,
              grzybiarzeError: _grzybiarzeError,
            ),
    );
  }
}

class _OverviewTab extends ConsumerWidget {
  const _OverviewTab({
    required this.itemId,
    required this.grzybobranieName,
    required this.grzybobranieLoading,
    required this.grzybobranieError,
    required this.grzybiarze,
    required this.grzybiarzeError,
  });

  final String itemId;
  final String? grzybobranieName;
  final bool grzybobranieLoading;
  final Object? grzybobranieError;
  final List<Grzybiarz> grzybiarze;
  final Object? grzybiarzeError;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final z = ref.watch(zadaniaControllerProvider).selected;
    if (z == null || z.id != itemId) {
      return const SizedBox.shrink();
    }
    final compact = context.isCompact;
    final grzybobranieId = z.grzybobranieId;
    final grzybobranie = grzybobranieId == null
        ? '—'
        : grzybobranieLoading
        ? 'Wczytywanie…'
        : grzybobranieError != null
        ? 'Nie udało się wczytać nazwy — id: $grzybobranieId'
        : grzybobranieName ?? 'Grzybobranie (#$grzybobranieId)';
    final createdBy = _userLabel(z.createdById);
    final assignedTo = _userLabel(z.assignedToId);

    return AdaptivePage(
      child: SingleChildScrollView(
        child: PaperPanel(
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.stretch,
            children: [
              DetailMeta(
                label: 'Status',
                icon: Icons.flag_outlined,
                value: z.status?.label ?? '—',
                stacked: compact,
                trailing: z.status == null
                    ? null
                    : StatusPill(
                        label: z.status!.label,
                        color: zadanieStatusColor(z.status!),
                      ),
              ),
              DetailMeta(
                label: 'Grzybobranie',
                icon: Icons.forest_outlined,
                value: grzybobranie,
                stacked: compact,
                trailing: grzybobranieId == null
                    ? null
                    : InkWell(
                        borderRadius: BorderRadius.circular(8),
                        onTap: () =>
                            context.push('/grzybobrania/$grzybobranieId'),
                        child: Padding(
                          padding: const EdgeInsets.symmetric(vertical: 2),
                          child: Row(
                            mainAxisSize: MainAxisSize.min,
                            children: [
                              Flexible(
                                child: Text(
                                  grzybobranie,
                                  style: Theme.of(context).textTheme.bodyLarge
                                      ?.copyWith(
                                        color: OnlyShroomsTheme.moss,
                                        fontWeight: FontWeight.w600,
                                        decoration: TextDecoration.underline,
                                        decorationColor: OnlyShroomsTheme.moss
                                            .withValues(alpha: 0.4),
                                      ),
                                ),
                              ),
                              const SizedBox(width: 4),
                              const Icon(
                                Icons.open_in_new,
                                size: 15,
                                color: OnlyShroomsTheme.moss,
                              ),
                            ],
                          ),
                        ),
                      ),
              ),
              DetailMeta(
                label: 'Utworzone przez',
                icon: Icons.person_outline,
                value: createdBy,
                stacked: compact,
              ),
              DetailMeta(
                label: 'Przypisane do',
                icon: Icons.assignment_ind_outlined,
                value: assignedTo,
                stacked: compact,
              ),
              const Padding(
                padding: EdgeInsets.symmetric(vertical: 12),
                child: Divider(),
              ),
              Text('Opis', style: Theme.of(context).textTheme.titleMedium),
              const SizedBox(height: 6),
              Text(
                z.opis?.isNotEmpty == true ? z.opis! : 'Brak opisu',
                style: z.opis?.isNotEmpty == true
                    ? Theme.of(context).textTheme.bodyMedium
                    : Theme.of(context).textTheme.bodyMedium?.copyWith(
                        color: OnlyShroomsTheme.bark.withValues(alpha: 0.6),
                        fontStyle: FontStyle.italic,
                      ),
              ),
            ],
          ),
        ),
      ),
    );
  }

  String _userLabel(String? id) {
    if (id == null || id.isEmpty) return '—';
    for (final user in grzybiarze) {
      if (user.id == id) return user.displayName;
    }
    return grzybiarzeError == null
        ? 'id: $id'
        : 'id: $id (nie udało się wczytać nazwy)';
  }
}
