import 'dart:ui';

import 'package:flutter/material.dart';
import 'package:onlyshrooms/app_theme.dart';
import 'package:onlyshrooms/core/responsive.dart';
import 'package:onlyshrooms/domain/status.dart';
import 'package:onlyshrooms/domain/status_zadania.dart';

/// Frosted forest pane used for bars, login, and profile glass.
class ForestGlass extends StatelessWidget {
  const ForestGlass({
    super.key,
    required this.child,
    this.border,
    this.borderRadius,
    this.padding,
    this.sigma = 18,
    this.fill = OnlyShroomsTheme.glassFill,
  });

  final Widget child;
  final Border? border;
  final BorderRadius? borderRadius;
  final EdgeInsetsGeometry? padding;
  final double sigma;
  final Color fill;

  @override
  Widget build(BuildContext context) {
    final radius = borderRadius ?? BorderRadius.zero;
    return ClipRRect(
      borderRadius: radius,
      child: BackdropFilter(
        filter: ImageFilter.blur(sigmaX: sigma, sigmaY: sigma),
        child: DecoratedBox(
          decoration: BoxDecoration(
            color: fill,
            borderRadius: radius,
            border: border,
          ),
          child: padding == null
              ? child
              : Padding(padding: padding!, child: child),
        ),
      ),
    );
  }
}

class ForestAppBar extends StatelessWidget implements PreferredSizeWidget {
  const ForestAppBar({
    super.key,
    this.title,
    this.leading,
    this.actions,
    this.bottom,
    this.automaticallyImplyLeading = true,
  });

  final Widget? title;
  final Widget? leading;
  final List<Widget>? actions;
  final PreferredSizeWidget? bottom;
  final bool automaticallyImplyLeading;

  @override
  Size get preferredSize =>
      Size.fromHeight(kToolbarHeight + (bottom?.preferredSize.height ?? 0));

  @override
  Widget build(BuildContext context) {
    return AppBar(
      automaticallyImplyLeading: automaticallyImplyLeading,
      leading: leading,
      title: title,
      actions: actions,
      bottom: bottom,
      forceMaterialTransparency: true,
      flexibleSpace: const ForestGlass(
        border: Border(bottom: BorderSide(color: OnlyShroomsTheme.hairline)),
        child: SizedBox.expand(),
      ),
    );
  }
}

class BrandLockup extends StatelessWidget {
  const BrandLockup({super.key, this.onTap, this.compact = false});

  final VoidCallback? onTap;
  final bool compact;

  @override
  Widget build(BuildContext context) {
    final row = Row(
      mainAxisSize: MainAxisSize.min,
      children: [
        const BrandMark(size: 32),
        const SizedBox(width: 10),
        Text(
          'OnlyShrooms',
          style: TextStyle(
            fontFamily: OnlyShroomsTheme.displayFont,
            color: OnlyShroomsTheme.cream,
            fontWeight: FontWeight.w600,
            fontSize: compact ? 20 : 22,
            letterSpacing: -0.3,
          ),
        ),
      ],
    );
    if (onTap == null) return row;
    return Semantics(
      button: true,
      label: 'Strona główna',
      child: InkWell(
        borderRadius: BorderRadius.circular(10),
        onTap: onTap,
        child: Padding(
          padding: const EdgeInsets.symmetric(vertical: 4, horizontal: 2),
          child: row,
        ),
      ),
    );
  }
}

class BrandMark extends StatelessWidget {
  const BrandMark({super.key, this.size = 28});

  final double size;

  @override
  Widget build(BuildContext context) {
    return ClipRRect(
      borderRadius: BorderRadius.circular(size * 0.22),
      child: Image.asset(
        'assets/mushrooms.png',
        width: size,
        height: size,
        fit: BoxFit.cover,
        filterQuality: FilterQuality.medium,
        semanticLabel: 'OnlyShrooms',
      ),
    );
  }
}

class ForestNavBar extends StatelessWidget {
  const ForestNavBar({
    super.key,
    required this.selectedIndex,
    required this.onDestinationSelected,
    required this.hasUnread,
  });

  final int selectedIndex;
  final ValueChanged<int> onDestinationSelected;
  final bool hasUnread;

  @override
  Widget build(BuildContext context) {
    final clustered = !context.isCompact;
    final bar = NavigationBar(
      selectedIndex: selectedIndex,
      onDestinationSelected: onDestinationSelected,
      backgroundColor: Colors.transparent,
      destinations: [
        const NavigationDestination(
          icon: Icon(Icons.forest_outlined),
          selectedIcon: Icon(Icons.forest),
          label: 'Grzybobrania',
        ),
        const NavigationDestination(
          icon: Icon(Icons.task_alt_outlined),
          selectedIcon: Icon(Icons.task_alt),
          label: 'Zadania',
        ),
        NavigationDestination(
          icon: Badge(
            isLabelVisible: hasUnread,
            smallSize: 10,
            backgroundColor: OnlyShroomsTheme.inactiveFilterBackground,
            child: const Icon(Icons.chat_bubble_outline),
          ),
          selectedIcon: Badge(
            isLabelVisible: hasUnread,
            smallSize: 10,
            backgroundColor: OnlyShroomsTheme.inactiveFilterBackground,
            child: const Icon(Icons.chat_bubble),
          ),
          label: 'Chat',
        ),
        const NavigationDestination(
          icon: Icon(Icons.person_outline),
          selectedIcon: Icon(Icons.person),
          label: 'Profil',
        ),
      ],
    );

    return ForestGlass(
      border: const Border(top: BorderSide(color: OnlyShroomsTheme.hairline)),
      child: clustered
          ? Align(
              alignment: Alignment.center,
              heightFactor: 1,
              child: ConstrainedBox(
                constraints: const BoxConstraints(maxWidth: 560),
                child: bar,
              ),
            )
          : bar,
    );
  }
}

class PaperPanel extends StatelessWidget {
  const PaperPanel({super.key, required this.child, this.padding});

  final Widget child;
  final EdgeInsetsGeometry? padding;

  @override
  Widget build(BuildContext context) {
    return DecoratedBox(
      decoration: BoxDecoration(
        color: OnlyShroomsTheme.detailPanelBackground,
        borderRadius: BorderRadius.circular(OnlyShroomsTheme.radiusMd),
        border: Border.all(color: OnlyShroomsTheme.paperBorder),
      ),
      child: Padding(
        padding: padding ?? const EdgeInsets.fromLTRB(20, 18, 20, 20),
        child: child,
      ),
    );
  }
}

class AuthGlassCard extends StatelessWidget {
  const AuthGlassCard({super.key, required this.child});

  final Widget child;

  @override
  Widget build(BuildContext context) {
    return ForestGlass(
      borderRadius: BorderRadius.circular(OnlyShroomsTheme.radiusLg),
      border: Border.all(color: OnlyShroomsTheme.hairline),
      fill: OnlyShroomsTheme.bark.withValues(alpha: 0.46),
      padding: const EdgeInsets.fromLTRB(22, 24, 22, 20),
      child: child,
    );
  }
}

class StatusPill extends StatelessWidget {
  const StatusPill({super.key, required this.label, required this.color});

  final String label;
  final Color color;

  @override
  Widget build(BuildContext context) {
    return Container(
      padding: const EdgeInsets.symmetric(horizontal: 9, vertical: 4),
      decoration: BoxDecoration(
        color: color.withValues(alpha: 0.16),
        borderRadius: BorderRadius.circular(999),
        border: Border.all(color: color.withValues(alpha: 0.35)),
      ),
      child: Text(
        label,
        style: TextStyle(
          color: OnlyShroomsTheme.bark,
          fontSize: 12,
          fontWeight: FontWeight.w600,
          fontFamily: OnlyShroomsTheme.uiFont,
        ),
      ),
    );
  }
}

Color grzybobranieStatusColor(GrzybobranieStatus status) {
  switch (status) {
    case GrzybobranieStatus.planowane:
      return OnlyShroomsTheme.mist;
    case GrzybobranieStatus.odroczone:
      return OnlyShroomsTheme.amber;
    case GrzybobranieStatus.wToku:
      return OnlyShroomsTheme.leaf;
    case GrzybobranieStatus.zakonczone:
      return const Color(0xFF8A8175);
    case GrzybobranieStatus.zarchiwizowane:
      return OnlyShroomsTheme.bark;
  }
}

Color zadanieStatusColor(ZadanieStatus status) {
  switch (status) {
    case ZadanieStatus.otwarte:
      return OnlyShroomsTheme.leaf;
    case ZadanieStatus.zamkniete:
      return OnlyShroomsTheme.amber;
    case ZadanieStatus.zarchiwizowane:
      return const Color(0xFF8A8175);
  }
}

class ForestListCard extends StatelessWidget {
  const ForestListCard({
    super.key,
    required this.child,
    this.accent,
    this.onTap,
  });

  final Widget child;
  final Color? accent;
  final VoidCallback? onTap;

  @override
  Widget build(BuildContext context) {
    final content = DecoratedBox(
      decoration: BoxDecoration(
        border: Border(
          left: BorderSide(color: accent ?? OnlyShroomsTheme.moss, width: 3),
        ),
      ),
      child: child,
    );
    return Card(
      clipBehavior: Clip.antiAlias,
      child: onTap == null ? content : InkWell(onTap: onTap, child: content),
    );
  }
}

class SearchToolbar extends StatelessWidget {
  const SearchToolbar({
    super.key,
    required this.controller,
    required this.onSearch,
    required this.filterButton,
    required this.compact,
    this.hintText = 'Szukaj po nazwie…',
  });

  final TextEditingController controller;
  final VoidCallback onSearch;
  final Widget filterButton;
  final bool compact;
  final String hintText;

  @override
  Widget build(BuildContext context) {
    return Row(
      children: [
        Expanded(
          child: TextField(
            controller: controller,
            decoration: InputDecoration(
              hintText: hintText,
              prefixIcon: const Icon(Icons.search),
              isDense: compact,
            ),
            textInputAction: TextInputAction.search,
            onSubmitted: (_) => onSearch(),
          ),
        ),
        const SizedBox(width: 8),
        filterButton,
        const SizedBox(width: 8),
        SizedBox(
          width: compact ? 48 : 96,
          height: 48,
          child: FilledButton(
            onPressed: onSearch,
            style: FilledButton.styleFrom(
              minimumSize: Size(compact ? 48 : 96, 48),
              padding: EdgeInsets.zero,
            ),
            child: compact ? const Icon(Icons.search) : const Text('Szukaj'),
          ),
        ),
      ],
    );
  }
}

class FilterWellButton extends StatelessWidget {
  const FilterWellButton({
    super.key,
    required this.tooltip,
    required this.onPressed,
  });

  final String tooltip;
  final VoidCallback onPressed;

  @override
  Widget build(BuildContext context) {
    return SizedBox(
      width: 48,
      height: 48,
      child: Material(
        color: OnlyShroomsTheme.paper.withValues(alpha: 0.18),
        shape: RoundedRectangleBorder(
          borderRadius: BorderRadius.circular(OnlyShroomsTheme.radiusSm),
          side: const BorderSide(color: OnlyShroomsTheme.hairline),
        ),
        child: IconButton(
          tooltip: tooltip,
          color: OnlyShroomsTheme.cream,
          onPressed: onPressed,
          icon: const Icon(Icons.filter_list),
        ),
      ),
    );
  }
}

class DetailMeta extends StatelessWidget {
  const DetailMeta({
    super.key,
    required this.label,
    required this.value,
    this.trailing,
    this.stacked = false,
  });

  final String label;
  final String value;
  final Widget? trailing;
  final bool stacked;

  @override
  Widget build(BuildContext context) {
    final labelStyle = Theme.of(context).textTheme.labelSmall?.copyWith(
      color: OnlyShroomsTheme.bark.withValues(alpha: 0.62),
      letterSpacing: 0.7,
      fontWeight: FontWeight.w700,
    );
    final valueStyle = Theme.of(context).textTheme.bodyLarge?.copyWith(
      color: OnlyShroomsTheme.bark,
      fontWeight: FontWeight.w500,
    );
    final valueRow = Row(
      children: [
        Expanded(
          child: trailing == null ? Text(value, style: valueStyle) : trailing!,
        ),
      ],
    );
    if (stacked) {
      return Padding(
        padding: const EdgeInsets.only(bottom: 12),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Text(label, style: labelStyle),
            const SizedBox(height: 3),
            valueRow,
          ],
        ),
      );
    }
    return Padding(
      padding: const EdgeInsets.only(bottom: 10),
      child: Row(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          SizedBox(width: 128, child: Text(label, style: labelStyle)),
          Expanded(child: valueRow),
        ],
      ),
    );
  }
}

class CreamPager extends StatelessWidget {
  const CreamPager({
    super.key,
    required this.label,
    required this.hasPrevious,
    required this.hasNext,
    required this.onPrevious,
    required this.onNext,
  });

  final String label;
  final bool hasPrevious;
  final bool hasNext;
  final VoidCallback onPrevious;
  final VoidCallback onNext;

  @override
  Widget build(BuildContext context) {
    return Wrap(
      alignment: WrapAlignment.spaceBetween,
      crossAxisAlignment: WrapCrossAlignment.center,
      spacing: 8,
      runSpacing: 4,
      children: [
        Text(
          label,
          style: Theme.of(
            context,
          ).textTheme.bodySmall?.copyWith(color: OnlyShroomsTheme.cream),
        ),
        Row(
          mainAxisSize: MainAxisSize.min,
          children: [
            IconButton(
              style: IconButton.styleFrom(
                foregroundColor: OnlyShroomsTheme.cream,
                disabledForegroundColor: OnlyShroomsTheme.cream.withValues(
                  alpha: 0.5,
                ),
              ),
              onPressed: hasPrevious ? onPrevious : null,
              icon: const Icon(Icons.chevron_left),
            ),
            IconButton(
              style: IconButton.styleFrom(
                foregroundColor: OnlyShroomsTheme.cream,
                disabledForegroundColor: OnlyShroomsTheme.cream.withValues(
                  alpha: 0.5,
                ),
              ),
              onPressed: hasNext ? onNext : null,
              icon: const Icon(Icons.chevron_right),
            ),
          ],
        ),
      ],
    );
  }
}

/// Keeps the scaffold FAB on the content column instead of the monitor edge.
class ColumnFab extends StatelessWidget {
  const ColumnFab({super.key, required this.child});

  final Widget child;

  @override
  Widget build(BuildContext context) {
    return Padding(
      padding: EdgeInsets.only(right: context.fabColumnInset),
      child: child,
    );
  }
}

class EmptyForestMessage extends StatelessWidget {
  const EmptyForestMessage(this.text, {super.key});

  final String text;

  @override
  Widget build(BuildContext context) {
    return Center(
      child: Text(
        text,
        textAlign: TextAlign.center,
        style: const TextStyle(
          color: OnlyShroomsTheme.cream,
          fontFamily: OnlyShroomsTheme.uiFont,
          fontSize: 15,
        ),
      ),
    );
  }
}
