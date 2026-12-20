import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:onlyshrooms/app_theme.dart';
import 'package:onlyshrooms/ui/forest_chrome.dart';

void main() {
  testWidgets('clustered nav stays at the bottom on wide screens', (
    tester,
  ) async {
    tester.view.physicalSize = const Size(1600, 900);
    tester.view.devicePixelRatio = 1;
    addTearDown(tester.view.resetPhysicalSize);
    addTearDown(tester.view.resetDevicePixelRatio);

    await tester.pumpWidget(
      MaterialApp(
        theme: OnlyShroomsTheme.light(),
        home: Scaffold(
          appBar: const ForestAppBar(title: BrandLockup()),
          body: const Center(child: Text('BODY')),
          bottomNavigationBar: ForestNavBar(
            selectedIndex: 0,
            onDestinationSelected: (_) {},
            hasUnread: false,
          ),
        ),
      ),
    );

    expect(find.text('OnlyShrooms'), findsOneWidget);
    expect(find.text('BODY'), findsOneWidget);

    final body = tester.getRect(find.text('BODY'));
    final nav = tester.getRect(find.text('Grzybobrania'));
    expect(nav.top, greaterThan(700));
    expect(body.bottom, lessThan(nav.top));
    expect(body.height, greaterThan(0));
  });

  testWidgets('compact nav stays at the bottom', (tester) async {
    tester.view.physicalSize = const Size(390, 844);
    tester.view.devicePixelRatio = 1;
    addTearDown(tester.view.resetPhysicalSize);
    addTearDown(tester.view.resetDevicePixelRatio);

    await tester.pumpWidget(
      MaterialApp(
        theme: OnlyShroomsTheme.light(),
        home: Scaffold(
          appBar: const ForestAppBar(title: BrandLockup(compact: true)),
          body: const Center(child: Text('BODY')),
          bottomNavigationBar: ForestNavBar(
            selectedIndex: 0,
            onDestinationSelected: (_) {},
            hasUnread: false,
          ),
        ),
      ),
    );

    final nav = tester.getRect(find.text('Grzybobrania'));
    expect(nav.top, greaterThan(700));
  });
}
