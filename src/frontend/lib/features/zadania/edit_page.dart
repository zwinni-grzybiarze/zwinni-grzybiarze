import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:onlyshrooms/app_theme.dart';
import 'package:onlyshrooms/core/navigation.dart';
import 'package:onlyshrooms/core/responsive.dart';
import 'package:onlyshrooms/domain/grzybobranie.dart';
import 'package:onlyshrooms/domain/grzybiarz.dart';
import 'package:onlyshrooms/domain/zadanie.dart';
import 'package:onlyshrooms/domain/status_zadania.dart';
import 'package:onlyshrooms/domain/status.dart';
import 'package:onlyshrooms/features/grzybobrania/grzybobrania_controller.dart';
import 'package:onlyshrooms/features/grzybiarze/grzybiarze_controller.dart';
import 'package:onlyshrooms/features/zadania/zadania_controller.dart';

class ZadanieEditPage extends ConsumerStatefulWidget {
  const ZadanieEditPage({
    super.key,
    this.id,
    this.initialGrzybobranieId,
    this.returnToGrzybobranieId,
    this.returnToPath,
  });

  final String? id;
  final String? initialGrzybobranieId;
  final String? returnToGrzybobranieId;
  final String? returnToPath;

  bool get isNew => id == null || id == 'new';

  @override
  ConsumerState<ZadanieEditPage> createState() => _ZadanieEditPageState();
}

class _ZadanieEditPageState extends ConsumerState<ZadanieEditPage> {
  final _formKey = GlobalKey<FormState>();
  final _nazwa = TextEditingController();
  final _opis = TextEditingController();
  List<Grzybobranie> _grzybobrania = const [];
  List<Grzybiarz> _grzybiarze = const [];
  List<Grzybiarz> _assigneeCandidates = const [];
  String _grzybobranieSelection = '';
  String _assignedToSelection = '';
  String? _grzybobraniaError;
  String? _grzybiarzeError;
  String? _assigneesError;
  String? _createdById;
  ZadanieStatus _status = ZadanieStatus.otwarte;
  bool _loading = true;
  bool _saving = false;
  bool _loadingAssignees = false;
  String? _existingId;

  @override
  void initState() {
    super.initState();
    WidgetsBinding.instance.addPostFrameCallback((_) => _bootstrap());
  }

  Future<void> _bootstrap() async {
    _grzybobranieSelection = widget.initialGrzybobranieId ?? '';
    try {
      final repository = ref.read(grzybobranieRepositoryProvider);
      final grzybobrania = <Grzybobranie>[];
      var page = 0;
      while (true) {
        final result = await repository.list(
          page: page,
          size: 100,
          statuses: Set.of(GrzybobranieStatus.values),
        );
        grzybobrania.addAll(result.content);
        if (!result.hasNext) break;
        page = result.number + 1;
      }
      _grzybobrania = grzybobrania;
    } catch (e) {
      _grzybobraniaError = e.toString();
    }
    try {
      final users = await ref.read(grzybiarzRepositoryProvider).list();
      users.sort(
        (left, right) => left.displayName.compareTo(right.displayName),
      );
      _grzybiarze = users;
    } catch (e) {
      _grzybiarzeError = e.toString();
    }
    if (!mounted) return;
    if (!widget.isNew) {
      final ctrl = ref.read(zadaniaControllerProvider.notifier);
      await ctrl.loadDetail(widget.id!);
      final z = ctrl.selected;
      if (z != null) {
        _existingId = z.id;
        _nazwa.text = z.nazwa;
        _opis.text = z.opis ?? '';
        _grzybobranieSelection = z.grzybobranieId ?? '';
        _assignedToSelection = z.assignedToId ?? '';
        _createdById = z.createdById ?? _createdById;
        _status = z.status ?? ZadanieStatus.otwarte;
      }
    }
    await _refreshAssigneeCandidates(clearInvalidSelection: false);
    if (mounted) setState(() => _loading = false);
  }

  Future<void> _refreshAssigneeCandidates({bool clearInvalidSelection = true}) async {
    setState(() {
      _loadingAssignees = true;
      _assigneesError = null;
    });
    try {
      List<Grzybiarz> candidates;
      if (_grzybobranieSelection.isEmpty) {
        candidates = List.of(_grzybiarze);
      } else {
        candidates = await ref
            .read(grzybobranieRepositoryProvider)
            .listCzlonkowie(_grzybobranieSelection);
        candidates.sort(
          (left, right) => left.displayName.compareTo(right.displayName),
        );
      }
      if (!mounted) return;
      setState(() {
        _assigneeCandidates = candidates;
        if (clearInvalidSelection &&
            _assignedToSelection.isNotEmpty &&
            !_assigneeCandidates.any((u) => u.id == _assignedToSelection)) {
          _assignedToSelection = '';
        }
        _loadingAssignees = false;
      });
    } catch (e) {
      if (!mounted) return;
      setState(() {
        _assigneeCandidates = const [];
        _assigneesError = e.toString();
        _loadingAssignees = false;
      });
    }
  }

  @override
  void dispose() {
    _nazwa.dispose();
    _opis.dispose();
    super.dispose();
  }

  Future<void> _save() async {
    if (!_formKey.currentState!.validate()) return;

    setState(() => _saving = true);
    final item = Zadanie(
      id: _existingId ?? 'new',
      nazwa: _nazwa.text.trim(),
      grzybobranieId: _grzybobranieSelection.isEmpty
          ? null
          : _grzybobranieSelection,
      assignedToId: _assignedToSelection.isEmpty ? null : _assignedToSelection,
      opis: _opis.text.trim(),
      fields: {'status': _status.apiValue},
    );
    try {
      final saved = await ref
          .read(zadaniaControllerProvider.notifier)
          .save(item, isNew: widget.isNew);
      if (mounted) {
        if (widget.returnToGrzybobranieId != null) {
          final parentId = widget.returnToGrzybobranieId!;
          popOrGo(context, '/grzybobrania/$parentId?tab=zadania');
        } else if (widget.isNew) {
          final location = Uri(
            path: '/zadania/${saved.id}',
            queryParameters: {
              if (widget.returnToPath != null) 'returnTo': widget.returnToPath,
            },
          ).toString();
          context.pushReplacement(location);
        } else {
          popOrGo(
            context,
            Uri(
              path: '/zadania/${saved.id}',
              queryParameters: {
                if (widget.returnToPath != null)
                  'returnTo': widget.returnToPath,
              },
            ).toString(),
          );
        }
      }
    } catch (e) {
      if (mounted) {
        ScaffoldMessenger.of(
          context,
        ).showSnackBar(SnackBar(content: Text('Błąd zapisu: $e')));
      }
    } finally {
      if (mounted) setState(() => _saving = false);
    }
  }

  String get _createdByLabel {
    final id = _createdById;
    if (id == null || id.isEmpty) {
      return widget.isNew ? 'Ustawiane automatycznie przy zapisie' : '—';
    }
    for (final user in _grzybiarze) {
      if (user.id == id) return user.displayName;
    }
    return 'id: $id';
  }

  @override
  Widget build(BuildContext context) {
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
        leading: BackButton(
          onPressed: () {
            if (widget.isNew) {
              popOrGo(
                context,
                widget.returnToPath ??
                    (widget.returnToGrzybobranieId != null
                        ? '/grzybobrania/${widget.returnToGrzybobranieId}?tab=zadania'
                        : '/zadania'),
              );
            } else {
              popOrGo(
                context,
                Uri(
                  path: '/zadania/${widget.id}',
                  queryParameters: {
                    if (widget.returnToPath != null)
                      'returnTo': widget.returnToPath!,
                  },
                ).toString(),
              );
            }
          },
        ),
        title: Text(widget.isNew ? 'Nowe zadanie' : 'Edycja zadania'),
      ),
      body: _loading
          ? const Center(child: CircularProgressIndicator())
          : AdaptivePage(
              maxWidth: context.formMaxWidth,
              child: SingleChildScrollView(
                child: Container(
                  padding: context.pagePadding,
                  decoration: BoxDecoration(
                    color: OnlyShroomsTheme.detailPanelBackground,
                    borderRadius: BorderRadius.circular(16),
                  ),
                  child: Form(
                    key: _formKey,
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.stretch,
                      children: [
                        TextFormField(
                          controller: _nazwa,
                          decoration: const InputDecoration(labelText: 'Nazwa'),
                          validator: (v) => (v == null || v.trim().isEmpty)
                              ? 'Wymagane'
                              : null,
                        ),
                        const SizedBox(height: 12),
                        TextFormField(
                          controller: _opis,
                          decoration: const InputDecoration(labelText: 'Opis'),
                          maxLines: 4,
                        ),
                        const SizedBox(height: 12),
                        TextFormField(
                          initialValue: _createdByLabel,
                          readOnly: true,
                          decoration: const InputDecoration(
                            labelText: 'Utworzone przez',
                          ),
                        ),
                        const SizedBox(height: 12),
                        DropdownButtonFormField<String>(
                          // ignore: deprecated_member_use
                          value: _grzybobranieSelection,
                          isExpanded: true,
                          decoration: const InputDecoration(
                            labelText: 'Grzybobranie (opcjonalnie)',
                          ),
                          items: [
                            const DropdownMenuItem<String>(
                              value: '',
                              child: Text('Bez grzybobrania'),
                            ),
                            ..._grzybobrania.map(
                              (g) => DropdownMenuItem<String>(
                                value: g.id,
                                child: Text(
                                  g.nazwa,
                                  overflow: TextOverflow.ellipsis,
                                ),
                              ),
                            ),
                            if (_grzybobranieSelection.isNotEmpty &&
                                !_grzybobrania.any(
                                  (g) => g.id == _grzybobranieSelection,
                                ))
                              DropdownMenuItem<String>(
                                value: _grzybobranieSelection,
                                child: Text(
                                  'Grzybobranie ($_grzybobranieSelection)',
                                ),
                              ),
                          ],
                          onChanged: (value) async {
                            setState(() => _grzybobranieSelection = value ?? '');
                            await _refreshAssigneeCandidates();
                          },
                        ),
                        if (_grzybobraniaError != null) ...[
                          const SizedBox(height: 4),
                          Text(
                            'Nie udało się wczytać grzybobrań: '
                            '$_grzybobraniaError',
                            style: TextStyle(
                              color: Theme.of(context).colorScheme.error,
                            ),
                          ),
                        ],
                        const SizedBox(height: 12),
                        DropdownButtonFormField<String>(
                          // ignore: deprecated_member_use
                          value: _assignedToSelection,
                          isExpanded: true,
                          decoration: InputDecoration(
                            labelText: _grzybobranieSelection.isEmpty
                                ? 'Przypisane do'
                                : 'Przypisane do (członek grzybobrania)',
                          ),
                          items: [
                            const DropdownMenuItem<String>(
                              value: '',
                              child: Text('Nieprzypisane'),
                            ),
                            ..._assigneeCandidates.map(
                              (user) => DropdownMenuItem<String>(
                                value: user.id,
                                child: Text(
                                  user.displayName,
                                  overflow: TextOverflow.ellipsis,
                                ),
                              ),
                            ),
                            if (_assignedToSelection.isNotEmpty &&
                                !_assigneeCandidates.any(
                                  (user) => user.id == _assignedToSelection,
                                ))
                              DropdownMenuItem<String>(
                                value: _assignedToSelection,
                                child: Text(
                                  'Użytkownik (id: $_assignedToSelection)',
                                ),
                              ),
                          ],
                          onChanged: _loadingAssignees
                              ? null
                              : (value) => setState(
                                  () => _assignedToSelection = value ?? '',
                                ),
                        ),
                        if (_grzybobranieSelection.isNotEmpty &&
                            _assigneeCandidates.isEmpty &&
                            _assigneesError == null &&
                            !_loadingAssignees) ...[
                          const SizedBox(height: 4),
                          Text(
                            'Brak członków grzybobrania — dodaj ich w zakładce Członkowie.',
                            style: TextStyle(
                              color: Theme.of(context).colorScheme.onSurfaceVariant,
                            ),
                          ),
                        ],
                        if (_assigneesError != null) ...[
                          const SizedBox(height: 4),
                          Text(
                            'Nie udało się wczytać listy przypisań: '
                            '$_assigneesError',
                            style: TextStyle(
                              color: Theme.of(context).colorScheme.error,
                            ),
                          ),
                        ],
                        if (_grzybiarzeError != null) ...[
                          const SizedBox(height: 4),
                          Text(
                            'Nie udało się wczytać listy użytkowników: '
                            '$_grzybiarzeError',
                            style: TextStyle(
                              color: Theme.of(context).colorScheme.error,
                            ),
                          ),
                        ],
                        const SizedBox(height: 12),
                        DropdownButtonFormField<ZadanieStatus>(
                          // ignore: deprecated_member_use
                          value: _status,
                          decoration: const InputDecoration(
                            labelText: 'Status',
                          ),
                          items: ZadanieStatus.values
                              .map(
                                (s) => DropdownMenuItem(
                                  value: s,
                                  child: Text(s.label),
                                ),
                              )
                              .toList(),
                          onChanged: (v) {
                            if (v != null) setState(() => _status = v);
                          },
                        ),
                        const SizedBox(height: 12),
                        FilledButton(
                          onPressed: _saving ? null : _save,
                          child: Padding(
                            padding: const EdgeInsets.symmetric(vertical: 12),
                            child: Text(_saving ? 'Zapisywanie…' : 'Zapisz'),
                          ),
                        ),
                        // Extra space so FAB / keyboard don't cover the button.
                        SizedBox(height: compact ? 24 : 8),
                      ],
                    ),
                  ),
                ),
              ),
            ),
    );
  }
}
