import 'package:flutter/material.dart';
import 'package:onlyshrooms/app_theme.dart';
import 'package:onlyshrooms/domain/grzybiarz.dart';

/// Paper plate for user profile views.
class ProfileCard extends StatelessWidget {
  const ProfileCard({super.key, required this.child});

  final Widget child;

  @override
  Widget build(BuildContext context) {
    return ConstrainedBox(
      constraints: const BoxConstraints(maxWidth: 420),
      child: DecoratedBox(
        decoration: BoxDecoration(
          color: OnlyShroomsTheme.paper,
          borderRadius: BorderRadius.circular(OnlyShroomsTheme.radiusLg),
          border: Border.all(color: OnlyShroomsTheme.paperBorder),
        ),
        child: Padding(
          padding: const EdgeInsets.symmetric(horizontal: 28, vertical: 32),
          child: SizedBox(width: double.infinity, child: child),
        ),
      ),
    );
  }
}

/// Compact stamp displaying a user's current role.
class UserRoleBadge extends StatelessWidget {
  const UserRoleBadge({super.key, required this.rola});

  final String rola;

  @override
  Widget build(BuildContext context) {
    final isAdmin = rola == 'Admin';
    final ink = isAdmin ? OnlyShroomsTheme.moss : OnlyShroomsTheme.bark;
    return Container(
      padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 5),
      decoration: BoxDecoration(
        color: isAdmin
            ? OnlyShroomsTheme.leaf.withValues(alpha: 0.14)
            : OnlyShroomsTheme.bark.withValues(alpha: 0.04),
        borderRadius: BorderRadius.circular(OnlyShroomsTheme.radiusSm),
        border: Border.all(
          color: isAdmin
              ? OnlyShroomsTheme.moss.withValues(alpha: 0.55)
              : OnlyShroomsTheme.paperBorder,
        ),
      ),
      child: Row(
        mainAxisSize: MainAxisSize.min,
        children: [
          Icon(
            isAdmin
                ? Icons.admin_panel_settings_outlined
                : Icons.person_outline,
            size: 16,
            color: ink,
          ),
          const SizedBox(width: 6),
          Text(
            Grzybiarz.formatRole(rola).toUpperCase(),
            style: Theme.of(context).textTheme.labelSmall?.copyWith(
              color: ink,
              fontWeight: FontWeight.w700,
              letterSpacing: 0.7,
            ),
          ),
        ],
      ),
    );
  }
}
