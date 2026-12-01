import 'dart:async';
import 'package:flutter/foundation.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:onlyshrooms/core/api_client.dart';
import 'package:onlyshrooms/core/page_response.dart';
import 'package:onlyshrooms/data/zadanie/zadanie_repository.dart';
import 'package:onlyshrooms/data/zadanie/http_zadanie_repository.dart';
import 'package:onlyshrooms/domain/zadanie.dart';
import 'package:onlyshrooms/domain/status_zadania.dart';
import 'package:onlyshrooms/domain/grzybiarz.dart';
import 'package:onlyshrooms/features/auth/auth_controller.dart';

final zadanieRepositoryProvider = Provider<ZadanieRepository>((ref) {
  return HttpZadanieRepository(createApiClient());
});

final zadaniaControllerProvider = ChangeNotifierProvider<ZadaniaController>((
  ref,
) {
  final controller = ZadaniaController(
    ref.watch(zadanieRepositoryProvider),
    () => ref.read(authControllerProvider).ready,
  );
  ref.listen(authControllerProvider, (previous, next) {
    if (next.ready &&
        (previous?.ready != true || previous?.user?.id != next.user?.id)) {
      unawaited(controller.loadList(page: 0));
    }
  });
  return controller;
});

class ZadaniaController extends ChangeNotifier {
  ZadaniaController(this._repo, [bool Function()? authReady])
    : _authReady = authReady ?? _alwaysReady;

  final ZadanieRepository _repo;
  final bool Function() _authReady;

  static bool _alwaysReady() => true;

  PageResponse<Zadanie>? page;
  String search = '';
  int pageIndex = 0;
  int pageSize = 5;
  bool loading = true;
  String? error;
  bool assignedToMe = true;
  bool createdByMe = true;
  Set<ZadanieStatus> selectedStatuses = {
    ZadanieStatus.otwarte,
    ZadanieStatus.zamkniete,
  };
  int _listRequestVersion = 0;

  Zadanie? selected;
  bool detailLoading = false;

  Future<void> loadList({int? page, String? nazwa}) async {
    final requestVersion = ++_listRequestVersion;
    loading = true;
    error = null;
    if (page != null) pageIndex = page;
    if (nazwa != null) search = nazwa;
    notifyListeners();
    if (!_authReady()) return;

    try {
      final result = await _repo.list(
        nazwa: search.isEmpty ? null : search,
        page: pageIndex,
        size: pageSize,
        assignedToMe: assignedToMe,
        createdByMe: createdByMe,
        statuses: selectedStatuses,
      );
      if (requestVersion == _listRequestVersion) this.page = result;
    } catch (e) {
      if (requestVersion == _listRequestVersion) error = e.toString();
    } finally {
      if (requestVersion == _listRequestVersion) {
        loading = false;
        notifyListeners();
      }
    }
  }

  Future<void> toggleAssignedFilter(bool value) async {
    assignedToMe = value;
    await loadList(page: 0);
  }

  Future<void> toggleCreatedFilter(bool value) async {
    createdByMe = value;
    await loadList(page: 0);
  }

  Future<void> toggleStatusFilter(ZadanieStatus status) async {
    final next = Set<ZadanieStatus>.of(selectedStatuses);
    if (!next.remove(status)) {
      next.add(status);
    }
    selectedStatuses = next;
    await loadList(page: 0);
  }

  Future<void> loadDetail(String id) async {
    detailLoading = true;
    error = null;
    notifyListeners();
    try {
      selected = await _repo.getById(id);
    } catch (e) {
      error = e.toString();
      selected = null;
    } finally {
      detailLoading = false;
      notifyListeners();
    }
  }

  Future<Zadanie> save(Zadanie item, {required bool isNew}) async {
    final saved = isNew ? await _repo.create(item) : await _repo.update(item);
    selected = saved;
    await loadList();
    return saved;
  }

  Future<void> addMember(String zadanieId, Grzybiarz member) async {
    await _repo.addCzlonnek(zadanieId, member);
    await loadDetail(zadanieId);
  }

  Future<void> removeMember(String zadanieId, String memberId) async {
    await _repo.removeCzlonnek(zadanieId, memberId);
    await loadDetail(zadanieId);
  }
}
