import 'package:onlyshrooms/core/page_response.dart';
import 'package:onlyshrooms/domain/grzybiarz.dart';
import 'package:onlyshrooms/domain/status_zadania.dart';
import 'package:onlyshrooms/domain/zadanie.dart';

abstract class ZadanieRepository {
  Future<PageResponse<Zadanie>> list({
    String? nazwa,
    int page = 0,
    int size = 10,
    String? sort,
    bool assignedToMe = true,
    bool createdByMe = true,
    String? currentUserId,
    Set<ZadanieStatus>? statuses,
  });

  Future<Zadanie?> getById(String id);

  Future<Zadanie> create(Zadanie item);

  Future<Zadanie> update(Zadanie item);

  Future<List<Grzybiarz>> listCzlonkowie(String zadanieId);

  Future<void> addCzlonnek(String zadanieId, Grzybiarz member);

  Future<void> removeCzlonnek(String zadaieId, String grzybiarzId);
}
