import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:onlyshrooms/core/api_client.dart';
import 'package:onlyshrooms/data/grzybiarz/grzybiarz_repository.dart';
import 'package:onlyshrooms/data/grzybiarz/http_grzybiarz_repository.dart';

final grzybiarzRepositoryProvider = Provider<GrzybiarzRepository>((ref) {
  return HttpGrzybiarzRepository(createApiClient());
});
