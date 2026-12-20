import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:onlyshrooms/core/responsive.dart';
import 'package:onlyshrooms/features/chat/chat_controller.dart';
import 'package:onlyshrooms/features/zadania/zadania_controller.dart';
import 'package:onlyshrooms/ui/forest_chrome.dart';

class MainShell extends ConsumerStatefulWidget {
  const MainShell({super.key, required this.navigationShell});

  final StatefulNavigationShell navigationShell;

  @override
  ConsumerState<MainShell> createState() => _MainShellState();
}

class _MainShellState extends ConsumerState<MainShell> {
  static const _zadaniaBranchIndex = 1;
  static const _chatBranchIndex = 2;

  @override
  void initState() {
    super.initState();
    WidgetsBinding.instance.addPostFrameCallback((_) {
      _syncTabViewing(widget.navigationShell.currentIndex);
    });
  }

  @override
  void didUpdateWidget(covariant MainShell oldWidget) {
    super.didUpdateWidget(oldWidget);
    final prev = oldWidget.navigationShell.currentIndex;
    final next = widget.navigationShell.currentIndex;
    if (prev != next) {
      _syncTabViewing(next);
    }
  }

  void _syncTabViewing(int index) {
    ref
        .read(zadaniaControllerProvider.notifier)
        .setViewingZadania(index == _zadaniaBranchIndex);
    ref
        .read(chatControllerProvider.notifier)
        .setViewingChat(index == _chatBranchIndex);
  }

  void _onDestinationSelected(int index) {
    widget.navigationShell.goBranch(
      index,
      initialLocation: index == widget.navigationShell.currentIndex,
    );
  }

  @override
  Widget build(BuildContext context) {
    // Keep hub connected app-wide for unread badges.
    final chat = ref.watch(chatControllerProvider);
    final hasUnread = chat.hasUnread;

    return Scaffold(
      appBar: ForestAppBar(
        title: BrandLockup(
          compact: context.isCompact,
          onTap: () => context.go('/'),
        ),
      ),
      body: widget.navigationShell,
      bottomNavigationBar: ForestNavBar(
        selectedIndex: widget.navigationShell.currentIndex,
        onDestinationSelected: _onDestinationSelected,
        hasUnread: hasUnread,
      ),
    );
  }
}
