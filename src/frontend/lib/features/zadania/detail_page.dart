import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:onlyshrooms/app_theme.dart';
import 'package:onlyshrooms/core/navigation.dart';
import 'package:onlyshrooms/core/user_facing_error.dart';
import 'package:onlyshrooms/core/responsive.dart';
import 'package:onlyshrooms/domain/grzybiarz.dart';
import 'package:onlyshrooms/features/grzybobrania/grzybobrania_controller.dart';
import 'package:onlyshrooms/features/grzybiarze/grzybiarze_controller.dart';
import 'package:onlyshrooms/features/auth/auth_controller.dart';
import 'package:onlyshrooms/features/zadania/zadania_controller.dart';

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
      _grzybiarzeError = formatUserFacingError(error);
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
        _grzybobranieError = formatUserFacingError(error);
        _grzybobranieLoading = false;
      });
    }
  }

  @override
  Widget build(BuildContext context) {
    final ctrl = ref.watch(zadaniaControllerProvider);
    final z = ctrl.selected;

    return Scaffold(
      appBar: AppBar(
        backgroundColor: OnlyShroomsTheme.forest,
        foregroundColor: Colors.white,
        elevation: 0,
        scrolledUnderElevation: 0,
        surfaceTintColor: Colors.transparent,
        shadowColor: Colors.transparent,
        toolbarHeight: kToolbarHeight,
        leading: BackButton(
          onPressed: () => popOrGo(context, widget.returnToPath ?? '/zadania'),
        ),
        title: Text(
          z?.nazwa != null ? 'Zadanie „${z!.nazwa}”' : 'Zadanie',
          maxLines: 1,
          overflow: TextOverflow.ellipsis,
        ),
        actions: [
          if (z != null && _canManage)
            IconButton(
              tooltip: 'Edytuj',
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
              icon: const Icon(Icons.edit),
            ),
        ],
      ),
      body: ctrl.detailLoading
          ? const Center(child: CircularProgressIndicator())
          : z == null
          ? Center(child: Text(ctrl.error ?? 'Nie znaleziono'))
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
        : '${grzybobranieName ?? 'Grzybobranie'} ($grzybobranieId)';
    final createdBy = _userLabel(z.createdById);
    final assignedTo = _userLabel(z.assignedToId);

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
                _stackRow('Status', z.status?.label ?? '—'),
                _stackRow('Grzybobranie', grzybobranie),
                _stackRow('Utworzone przez', createdBy),
                _stackRow('Przypisane do', assignedTo),
              ] else ...[
                _row('Status', z.status?.label ?? '—'),
                _row('Grzybobranie', grzybobranie),
                _row('Utworzone przez', createdBy),
                _row('Przypisane do', assignedTo),
              ],
              const SizedBox(height: 12),
              Text('Opis', style: Theme.of(context).textTheme.titleMedium),
              const SizedBox(height: 4),
              Text(z.opis?.isNotEmpty == true ? z.opis! : 'Brak opisu'),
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
