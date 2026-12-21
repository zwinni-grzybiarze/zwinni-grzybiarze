import 'dart:async';
import 'package:flutter/foundation.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:onlyshrooms/core/api_client.dart';
import 'package:onlyshrooms/core/config.dart';
import 'package:onlyshrooms/core/page_response.dart';
import 'package:onlyshrooms/core/user_facing_error.dart';
import 'package:onlyshrooms/data/zadanie/zadanie_repository.dart';
import 'package:onlyshrooms/data/zadanie/http_zadanie_repository.dart';
import 'package:onlyshrooms/data/zadanie/zadanie_hub_client.dart';
import 'package:onlyshrooms/domain/zadanie.dart';
import 'package:onlyshrooms/domain/status_zadania.dart';
import 'package:onlyshrooms/domain/grzybiarz.dart';
import 'package:onlyshrooms/features/auth/auth_controller.dart';

final zadanieRepositoryProvider = Provider<ZadanieRepository>((ref) {
  return HttpZadanieRepository(createApiClient());
});

final zadanieHubClientProvider = Provider<ZadanieHubClient>((ref) {
  if (AppConfig.useMockData) {
    return MockZadanieHubClient();
  }
  final hub = SignalRZadanieHubClient();
  ref.onDispose(() => unawaited(hub.disconnect()));
  return hub;
});

final zadaniaControllerProvider = ChangeNotifierProvider<ZadaniaController>((
  ref,
) {
  final controller = ZadaniaController(
    ref.watch(zadanieRepositoryProvider),
    authReady: () => ref.read(authControllerProvider).ready,
    hub: ref.watch(zadanieHubClientProvider),
  );
  // Select a value type: ChangeNotifier listen gets the same instance for
  // previous/next, so ready/user transitions would otherwise be invisible.
  ref.listen(
    authControllerProvider.select((a) => (a.ready, a.user?.id)),
    (previous, next) {
      final ready = next.$1;
      final userId = next.$2;
      if (ready &&
          userId != null &&
          userId != 'pending' &&
          (previous?.$1 != true || previous?.$2 != userId)) {
        unawaited(controller.loadList(page: 0));
        unawaited(controller.startAssignmentWatch(userId));
      } else if (userId == null || userId == 'pending') {
        unawaited(controller.stopAssignmentWatch());
      }
    },
    fireImmediately: true,
  );
  ref.onDispose(() => unawaited(controller.stopAssignmentWatch()));
  return controller;
});

class ZadaniaController extends ChangeNotifier {
  ZadaniaController(
    this._repo, {
    bool Function()? authReady,
    ZadanieHubClient? hub,
  }) : _authReady = authReady ?? _alwaysReady,
       _hub = hub;

  final ZadanieRepository _repo;
  final bool Function() _authReady;
  final ZadanieHubClient? _hub;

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
  bool _viewingZadania = false;
  StreamSubscription<TaskAssignedEvent>? _assignmentSub;
  String? _watchingUserId;

  Zadanie? selected;
  bool detailLoading = false;

  /// Called from [MainShell] when the Zadania tab is shown/hidden.
  void setViewingZadania(bool viewing) {
    final becameVisible = viewing && !_viewingZadania;
    _viewingZadania = viewing;
    if (becameVisible) {
      unawaited(loadList(showLoading: page == null));
    }
  }

  /// Subscribes to assignment pushes for [userId] (SignalR user group).
  Future<void> startAssignmentWatch(String userId) async {
    final hub = _hub;
    if (hub == null) return;
    if (_watchingUserId == userId && _assignmentSub != null) return;

    await stopAssignmentWatch();
    _watchingUserId = userId;
    _assignmentSub = hub.assignments.listen((_) {
      unawaited(loadList(showLoading: false));
    });
    try {
      await hub.connect(userId: userId);
    } catch (_) {
      // List still loads via REST; push is best-effort.
    }
  }

  Future<void> stopAssignmentWatch() async {
    await _assignmentSub?.cancel();
    _assignmentSub = null;
    _watchingUserId = null;
    final hub = _hub;
    if (hub == null) return;
    try {
      await hub.disconnect();
    } catch (_) {
      // Best-effort teardown.
    }
  }

  Future<void> loadList({
    int? page,
    String? nazwa,
    bool showLoading = true,
  }) async {
    final requestVersion = ++_listRequestVersion;
    error = null;
    if (page != null) pageIndex = page;
    if (nazwa != null) search = nazwa;
    if (showLoading) {
      loading = true;
      notifyListeners();
    }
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
    } catch (e, st) {
      // Background refreshes keep the last good page instead of blanking the list.
      if (requestVersion == _listRequestVersion &&
          (showLoading || this.page == null)) {
        error = formatUserFacingError(e, stackTrace: st);
      }
    } finally {
      if (requestVersion == _listRequestVersion) {
        loading = false;
        notifyListeners();
      }
    }
  }

  @override
  void dispose() {
    unawaited(stopAssignmentWatch());
    super.dispose();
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
    } catch (e, st) {
      error = formatUserFacingError(e, stackTrace: st);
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
