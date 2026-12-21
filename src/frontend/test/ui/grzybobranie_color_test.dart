import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:onlyshrooms/data/grzybobranie/mock_grzybobranie_repository.dart';
import 'package:onlyshrooms/features/grzybobrania/detail_page.dart';
import 'package:onlyshrooms/features/grzybobrania/grzybobrania_controller.dart';
import 'package:onlyshrooms/features/grzybobrania/list_page.dart';
import 'package:onlyshrooms/ui/forest_chrome.dart';

void main() {
  test('same grzybobranie id always maps to the same color', () {
    expect(colorForGrzybobranie('7'), colorForGrzybobranie('7'));
    expect(colorForGrzybobranie('abc'), colorForGrzybobranie('abc'));
  });

  test('nearby numeric ids get distinct colors', () {
    final colors = {
      for (var id = 1; id <= 12; id++) colorForGrzybobranie('$id'),
    };
    expect(colors, hasLength(12));
  });

  testWidgets('list tiles use the identity color on the left edge', (
    tester,
  ) async {
    await tester.pumpWidget(
      ProviderScope(
        overrides: [
          grzybobranieRepositoryProvider.overrideWithValue(
            MockGrzybobranieRepository(),
          ),
        ],
        child: const MaterialApp(home: GrzybobraniaListPage()),
      ),
    );
    await tester.pumpAndSettle();

    final cards = tester
        .widgetList<ForestListCard>(find.byType(ForestListCard))
        .toList();
    expect(cards, isNotEmpty);
    expect(cards.first.accent, colorForGrzybobranie('1'));
    expect(cards.map((card) => card.accent).toSet().length, cards.length);
  });

  testWidgets('detail panel uses the same identity color as the list tile', (
    tester,
  ) async {
    await tester.pumpWidget(
      ProviderScope(
        overrides: [
          grzybobranieRepositoryProvider.overrideWithValue(
            MockGrzybobranieRepository(),
          ),
        ],
        child: const MaterialApp(home: GrzybobranieDetailPage(id: '1')),
      ),
    );
    await tester.pumpAndSettle();

    final panel = tester.widget<PaperPanel>(find.byType(PaperPanel));
    expect(panel.accent, colorForGrzybobranie('1'));
  });
}
