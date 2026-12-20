import 'dart:ui';

import 'package:flutter/material.dart';
import 'package:onlyshrooms/app_theme.dart';
import 'package:onlyshrooms/core/responsive.dart';
import 'package:onlyshrooms/domain/status.dart';
import 'package:onlyshrooms/domain/status_zadania.dart';

/// Solid forest band used for bars. Blur stays off so the chrome reads as ink.
class ForestGlass extends StatelessWidget {
  const ForestGlass({
    super.key,
    required this.child,
    this.border,
    this.borderRadius,
    this.padding,
    this.sigma = 0,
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
    final pane = DecoratedBox(
      decoration: BoxDecoration(
        color: fill,
        borderRadius: radius,
        border: border,
      ),
      child: padding == null ? child : Padding(padding: padding!, child: child),
    );
    if (sigma <= 0) {
      return ClipRRect(borderRadius: radius, child: pane);
    }
    return ClipRRect(
      borderRadius: radius,
      child: BackdropFilter(
        filter: ImageFilter.blur(sigmaX: sigma, sigmaY: sigma),
        child: pane,
      ),
    );
  }
}

class AppBarOutlineButton extends StatelessWidget {
  const AppBarOutlineButton({
    super.key,
    required this.label,
    required this.icon,
    required this.onPressed,
    this.tooltip,
    this.compact = false,
    this.iconAtEnd = false,
  });

  final String label;
  final IconData icon;
  final VoidCallback onPressed;
  final String? tooltip;
  final bool compact;
  final bool iconAtEnd;

  @override
  Widget build(BuildContext context) {
    final style = OutlinedButton.styleFrom(
      foregroundColor: OnlyShroomsTheme.cream,
      backgroundColor: Colors.transparent,
      side: const BorderSide(color: OnlyShroomsTheme.hairline),
      shape: RoundedRectangleBorder(
        borderRadius: BorderRadius.circular(OnlyShroomsTheme.radiusSm),
      ),
      minimumSize: compact ? const Size(36, 36) : const Size(0, 36),
      padding: compact
          ? EdgeInsets.zero
          : const EdgeInsets.symmetric(horizontal: 12),
      tapTargetSize: MaterialTapTargetSize.shrinkWrap,
      textStyle: const TextStyle(
        fontFamily: OnlyShroomsTheme.uiFont,
        fontSize: 13,
        fontWeight: FontWeight.w600,
        letterSpacing: 0.3,
      ),
    );

    final iconWidget = Icon(icon, size: compact ? 18 : 16);
    final child = compact
        ? iconWidget
        : Row(
            mainAxisSize: MainAxisSize.min,
            children: iconAtEnd
                ? [Text(label), const SizedBox(width: 6), iconWidget]
                : [iconWidget, const SizedBox(width: 6), Text(label)],
          );

    return Center(
      child: Tooltip(
        message: tooltip ?? label,
        child: OutlinedButton(onPressed: onPressed, style: style, child: child),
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
        const BrandMark(size: 30),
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
        borderRadius: BorderRadius.circular(OnlyShroomsTheme.radiusSm),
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
    return Image.asset(
      'assets/mushrooms.png',
      width: size,
      height: size,
      fit: BoxFit.contain,
      filterQuality: FilterQuality.medium,
      semanticLabel: 'OnlyShrooms',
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
    final destinations = [
      _ForestNavDestination(
        selected: selectedIndex == 0,
        icon: Icons.forest_outlined,
        selectedIcon: Icons.forest,
        label: 'Grzybobrania',
        onTap: () => onDestinationSelected(0),
      ),
      _ForestNavDestination(
        selected: selectedIndex == 1,
        icon: Icons.menu_book_outlined,
        selectedIcon: Icons.menu_book,
        label: 'Zadania',
        onTap: () => onDestinationSelected(1),
      ),
      _ForestNavDestination(
        selected: selectedIndex == 2,
        icon: Icons.chat_bubble_outline,
        selectedIcon: Icons.chat_bubble,
        label: 'Chat',
        showUnread: hasUnread,
        onTap: () => onDestinationSelected(2),
      ),
      _ForestNavDestination(
        selected: selectedIndex == 3,
        icon: Icons.person_outline,
        selectedIcon: Icons.person,
        label: 'Profil',
        onTap: () => onDestinationSelected(3),
      ),
    ];

    final row = Row(
      children: [
        for (final destination in destinations) Expanded(child: destination),
      ],
    );

    return ForestGlass(
      border: const Border(top: BorderSide(color: OnlyShroomsTheme.hairline)),
      child: SafeArea(
        top: false,
        child: clustered
            ? Align(
                alignment: Alignment.center,
                heightFactor: 1,
                child: ConstrainedBox(
                  constraints: const BoxConstraints(maxWidth: 560),
                  child: row,
                ),
              )
            : row,
      ),
    );
  }
}

class _ForestNavDestination extends StatelessWidget {
  const _ForestNavDestination({
    required this.selected,
    required this.icon,
    required this.selectedIcon,
    required this.label,
    required this.onTap,
    this.showUnread = false,
  });

  final bool selected;
  final IconData icon;
  final IconData selectedIcon;
  final String label;
  final VoidCallback onTap;
  final bool showUnread;

  @override
  Widget build(BuildContext context) {
    final color = selected
        ? OnlyShroomsTheme.cream
        : OnlyShroomsTheme.cream.withValues(alpha: 0.62);
    final iconWidget = Icon(
      selected ? selectedIcon : icon,
      size: 20,
      color: color,
    );

    return Semantics(
      button: true,
      selected: selected,
      label: label,
      child: InkWell(
        onTap: onTap,
        child: Padding(
          padding: const EdgeInsets.fromLTRB(4, 10, 4, 8),
          child: Column(
            mainAxisSize: MainAxisSize.min,
            children: [
              Badge(
                isLabelVisible: showUnread,
                smallSize: 8,
                backgroundColor: OnlyShroomsTheme.amber,
                child: iconWidget,
              ),
              const SizedBox(height: 4),
              Text(
                label,
                maxLines: 1,
                overflow: TextOverflow.ellipsis,
                style: TextStyle(
                  fontFamily: OnlyShroomsTheme.uiFont,
                  color: color,
                  fontSize: 11,
                  fontWeight: selected ? FontWeight.w700 : FontWeight.w500,
                  letterSpacing: 0.45,
                ),
              ),
              const SizedBox(height: 5),
              AnimatedContainer(
                duration: const Duration(milliseconds: 180),
                height: 2,
                width: selected ? 22 : 0,
                color: selected ? OnlyShroomsTheme.amber : Colors.transparent,
              ),
            ],
          ),
        ),
      ),
    );
  }
}

class PaperPanel extends StatelessWidget {
  const PaperPanel({super.key, required this.child, this.padding, this.accent});

  final Widget child;
  final EdgeInsetsGeometry? padding;
  final Color? accent;

  @override
  Widget build(BuildContext context) {
    final radius = BorderRadius.circular(OnlyShroomsTheme.radiusMd);
    Widget content = Padding(
      padding: padding ?? const EdgeInsets.fromLTRB(20, 18, 20, 20),
      child: child,
    );
    if (accent != null) {
      content = DecoratedBox(
        decoration: BoxDecoration(
          border: Border(
            left: BorderSide(
              color: accent!,
              width: OnlyShroomsTheme.forageBarWidth,
            ),
          ),
        ),
        child: content,
      );
    }
    return DecoratedBox(
      decoration: BoxDecoration(
        color: OnlyShroomsTheme.detailPanelBackground,
        borderRadius: radius,
        border: Border.all(color: OnlyShroomsTheme.paperBorder),
      ),
      child: ClipRRect(borderRadius: radius, child: content),
    );
  }
}

class AuthGlassCard extends StatelessWidget {
  const AuthGlassCard({super.key, required this.child});

  final Widget child;

  @override
  Widget build(BuildContext context) {
    final radius = BorderRadius.circular(OnlyShroomsTheme.radiusLg);
    return DecoratedBox(
      decoration: BoxDecoration(
        color: OnlyShroomsTheme.paper,
        borderRadius: radius,
        border: Border.all(color: OnlyShroomsTheme.paperBorder),
      ),
      child: Padding(
        padding: const EdgeInsets.fromLTRB(22, 24, 22, 20),
        child: child,
      ),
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
      padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 4),
      decoration: BoxDecoration(
        borderRadius: BorderRadius.circular(OnlyShroomsTheme.radiusSm),
        border: Border.all(color: color.withValues(alpha: 0.8), width: 1.1),
      ),
      child: Text(
        label.toUpperCase(),
        style: TextStyle(
          color: OnlyShroomsTheme.bark.withValues(alpha: 0.88),
          fontSize: 10,
          fontWeight: FontWeight.w700,
          fontFamily: OnlyShroomsTheme.uiFont,
          letterSpacing: 0.7,
          height: 1.1,
        ),
      ),
    );
  }
}

/// Stable identity color for a grzybobranie. Derived only from [id], so every
/// client that sees the same event paints the same color.
Color colorForGrzybobranie(String id) {
  final seed = _grzybobranieColorSeed(id);
  final hue = (seed * 137.508) % 360.0;
  return HSLColor.fromAHSL(1, hue, 0.34, 0.38).toColor();
}

int _grzybobranieColorSeed(String id) {
  final parsed = int.tryParse(id);
  if (parsed != null) return parsed.abs();

  var hash = 2166136261;
  for (final code in id.codeUnits) {
    hash ^= code;
    hash = (hash * 16777619) & 0xFFFFFFFF;
  }
  return hash & 0x7FFFFFFF;
}

Color grzybobranieStatusColor(GrzybobranieStatus status) {
  switch (status) {
    case GrzybobranieStatus.planowane:
      return const Color(0xFF5E8F78);
    case GrzybobranieStatus.odroczone:
      return OnlyShroomsTheme.amber;
    case GrzybobranieStatus.wToku:
      return OnlyShroomsTheme.leaf;
    case GrzybobranieStatus.zakonczone:
      return const Color(0xFF8A8175);
    case GrzybobranieStatus.zarchiwizowane:
      return const Color(0xFF6B706A);
  }
}

Color zadanieStatusColor(ZadanieStatus status) {
  switch (status) {
    case ZadanieStatus.otwarte:
      return OnlyShroomsTheme.leaf;
    case ZadanieStatus.zamkniete:
      return OnlyShroomsTheme.amber;
    case ZadanieStatus.zarchiwizowane:
      return const Color(0xFF6B706A);
  }
}

class ForestListCard extends StatelessWidget {
  const ForestListCard({
    super.key,
    required this.child,
    this.accent,
    this.accentWidth = OnlyShroomsTheme.statusBarWidth,
    this.onTap,
  });

  final Widget child;
  final Color? accent;
  final double accentWidth;
  final VoidCallback? onTap;

  @override
  Widget build(BuildContext context) {
    final content = DecoratedBox(
      decoration: BoxDecoration(
        border: Border(
          left: BorderSide(
            color: accent ?? OnlyShroomsTheme.moss,
            width: accentWidth,
          ),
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
          child: ValueListenableBuilder<TextEditingValue>(
            valueListenable: controller,
            builder: (context, value, _) {
              return TextField(
                controller: controller,
                decoration: InputDecoration(
                  hintText: hintText,
                  prefixIcon: const Icon(Icons.search),
                  isDense: compact,
                  constraints: const BoxConstraints(minHeight: 48),
                  contentPadding: EdgeInsets.symmetric(
                    horizontal: 14,
                    vertical: compact ? 12 : 14,
                  ),
                  suffixIcon: value.text.isEmpty
                      ? null
                      : IconButton(
                          tooltip: 'Wyczyść',
                          onPressed: () {
                            controller.clear();
                            onSearch();
                          },
                          icon: const Icon(Icons.close, size: 18),
                        ),
                ),
                textInputAction: TextInputAction.search,
                onSubmitted: (_) => onSearch(),
              );
            },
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
    this.active = false,
  });

  final String tooltip;
  final VoidCallback onPressed;
  final bool active;

  @override
  Widget build(BuildContext context) {
    return SizedBox(
      width: 48,
      height: 48,
      child: Material(
        color: OnlyShroomsTheme.paper.withValues(alpha: active ? 0.94 : 0.82),
        shape: RoundedRectangleBorder(
          borderRadius: BorderRadius.circular(OnlyShroomsTheme.radiusSm),
          side: BorderSide(
            color: active
                ? OnlyShroomsTheme.amber
                : OnlyShroomsTheme.paperBorder,
          ),
        ),
        child: IconButton(
          tooltip: tooltip,
          color: OnlyShroomsTheme.bark,
          onPressed: onPressed,
          icon: Badge(
            isLabelVisible: active,
            smallSize: 8,
            backgroundColor: OnlyShroomsTheme.clay,
            child: const Icon(Icons.filter_list),
          ),
        ),
      ),
    );
  }
}

class FieldStampButton extends StatelessWidget {
  const FieldStampButton({
    super.key,
    required this.onPressed,
    required this.tooltip,
    required this.label,
    this.icon = Icons.add,
    this.compact = false,
  });

  final VoidCallback onPressed;
  final String tooltip;
  final String label;
  final IconData icon;
  final bool compact;

  @override
  Widget build(BuildContext context) {
    if (compact) {
      return SizedBox(
        width: 52,
        height: 52,
        child: Tooltip(
          message: tooltip,
          child: FilledButton(
            onPressed: onPressed,
            style: FilledButton.styleFrom(
              padding: EdgeInsets.zero,
              minimumSize: const Size(52, 52),
              tapTargetSize: MaterialTapTargetSize.shrinkWrap,
            ),
            child: Icon(icon),
          ),
        ),
      );
    }
    return SizedBox(
      height: 52,
      child: FilledButton.icon(
        onPressed: onPressed,
        icon: Icon(icon),
        label: Text(label),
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
    this.icon,
    this.stacked = false,
  });

  final String label;
  final String value;
  final Widget? trailing;
  final IconData? icon;
  final bool stacked;

  @override
  Widget build(BuildContext context) {
    final labelStyle = Theme.of(context).textTheme.labelSmall?.copyWith(
      color: OnlyShroomsTheme.bark.withValues(alpha: 0.58),
      letterSpacing: 1.1,
      fontWeight: FontWeight.w700,
    );
    final valueStyle = Theme.of(context).textTheme.bodyLarge?.copyWith(
      color: OnlyShroomsTheme.bark,
      fontWeight: FontWeight.w500,
    );
    final labelWidget = icon == null
        ? Text(label.toUpperCase(), style: labelStyle)
        : Row(
            mainAxisSize: MainAxisSize.min,
            crossAxisAlignment: CrossAxisAlignment.center,
            children: [
              Icon(
                icon,
                size: 13,
                color: OnlyShroomsTheme.clay.withValues(alpha: 0.9),
              ),
              const SizedBox(width: 6),
              Flexible(child: Text(label.toUpperCase(), style: labelStyle)),
            ],
          );
    final valueRow = Row(
      crossAxisAlignment: CrossAxisAlignment.center,
      children: [
        Expanded(
          child: trailing == null ? Text(value, style: valueStyle) : trailing!,
        ),
      ],
    );
    if (stacked) {
      return Padding(
        padding: const EdgeInsets.only(bottom: 14),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [labelWidget, const SizedBox(height: 4), valueRow],
        ),
      );
    }
    return Padding(
      padding: const EdgeInsets.only(bottom: 12),
      child: Row(
        crossAxisAlignment: CrossAxisAlignment.center,
        children: [
          SizedBox(
            width: 152,
            child: Align(alignment: Alignment.centerLeft, child: labelWidget),
          ),
          Expanded(
            child: Align(alignment: Alignment.centerLeft, child: valueRow),
          ),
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
    return Container(
      height: 52,
      padding: const EdgeInsets.fromLTRB(16, 0, 4, 0),
      decoration: BoxDecoration(
        color: OnlyShroomsTheme.paper,
        borderRadius: BorderRadius.circular(OnlyShroomsTheme.radiusMd),
        border: Border.all(color: OnlyShroomsTheme.paperBorder),
      ),
      child: Row(
        children: [
          Expanded(
            child: Text(
              label,
              maxLines: 1,
              overflow: TextOverflow.ellipsis,
              style: Theme.of(context).textTheme.bodySmall?.copyWith(
                color: OnlyShroomsTheme.bark,
                fontWeight: FontWeight.w600,
                letterSpacing: 0.3,
              ),
            ),
          ),
          IconButton(
            tooltip: 'Poprzednia strona',
            style: IconButton.styleFrom(
              foregroundColor: OnlyShroomsTheme.bark,
              disabledForegroundColor: OnlyShroomsTheme.bark.withValues(
                alpha: 0.3,
              ),
            ),
            onPressed: hasPrevious ? onPrevious : null,
            icon: const Icon(Icons.chevron_left),
          ),
          IconButton(
            tooltip: 'Następna strona',
            style: IconButton.styleFrom(
              foregroundColor: OnlyShroomsTheme.bark,
              disabledForegroundColor: OnlyShroomsTheme.bark.withValues(
                alpha: 0.3,
              ),
            ),
            onPressed: hasNext ? onNext : null,
            icon: const Icon(Icons.chevron_right),
          ),
        ],
      ),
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
  const EmptyForestMessage(
    this.text, {
    super.key,
    this.icon = Icons.forest_outlined,
    this.action,
  });

  final String text;
  final IconData icon;
  final Widget? action;

  @override
  Widget build(BuildContext context) {
    return Center(
      child: Padding(
        padding: const EdgeInsets.all(24),
        child: ConstrainedBox(
          constraints: const BoxConstraints(maxWidth: 360),
          child: DecoratedBox(
            decoration: BoxDecoration(
              color: OnlyShroomsTheme.paper,
              borderRadius: BorderRadius.circular(OnlyShroomsTheme.radiusLg),
              border: Border.all(color: OnlyShroomsTheme.paperBorder),
            ),
            child: Padding(
              padding: const EdgeInsets.symmetric(horizontal: 24, vertical: 22),
              child: Column(
                mainAxisSize: MainAxisSize.min,
                children: [
                  Icon(
                    icon,
                    size: 28,
                    color: OnlyShroomsTheme.moss.withValues(alpha: 0.85),
                  ),
                  const SizedBox(height: 10),
                  Text(
                    text,
                    textAlign: TextAlign.center,
                    style: const TextStyle(
                      color: OnlyShroomsTheme.bark,
                      fontFamily: OnlyShroomsTheme.uiFont,
                      fontSize: 15,
                      fontWeight: FontWeight.w500,
                      height: 1.4,
                    ),
                  ),
                  if (action != null) ...[const SizedBox(height: 14), action!],
                ],
              ),
            ),
          ),
        ),
      ),
    );
  }
}
