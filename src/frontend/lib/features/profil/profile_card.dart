import 'package:flutter/material.dart';
import 'package:onlyshrooms/app_theme.dart';
import 'package:onlyshrooms/domain/grzybiarz.dart';
import 'package:onlyshrooms/ui/forest_chrome.dart';

/// Framed translucent container for user profile views.
class ProfileCard extends StatelessWidget {
  const ProfileCard({super.key, required this.child});

  final Widget child;

  @override
  Widget build(BuildContext context) {
    return ConstrainedBox(
      constraints: const BoxConstraints(maxWidth: 420),
      child: ForestGlass(
        borderRadius: BorderRadius.circular(OnlyShroomsTheme.radiusLg),
        border: Border.all(
          color: OnlyShroomsTheme.cream.withValues(alpha: 0.28),
        ),
        fill: OnlyShroomsTheme.bark.withValues(alpha: 0.46),
        padding: const EdgeInsets.symmetric(horizontal: 28, vertical: 32),
        child: SizedBox(width: double.infinity, child: child),
      ),
    );
  }
}

/// Compact pill displaying a user's current role.
class UserRoleBadge extends StatelessWidget {
  const UserRoleBadge({super.key, required this.rola});

  final String rola;

  @override
  Widget build(BuildContext context) {
    final isAdmin = rola == 'Admin';
    const cream = OnlyShroomsTheme.cream;
    return Container(
      padding: const EdgeInsets.symmetric(horizontal: 12, vertical: 5),
      decoration: BoxDecoration(
        color: isAdmin
            ? OnlyShroomsTheme.leaf.withValues(alpha: 0.35)
            : cream.withValues(alpha: 0.14),
        borderRadius: BorderRadius.circular(999),
        border: Border.all(
          color: cream.withValues(alpha: isAdmin ? 0.55 : 0.3),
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
            color: cream,
          ),
          const SizedBox(width: 6),
          Text(
            Grzybiarz.formatRole(rola),
            style: Theme.of(context).textTheme.labelMedium?.copyWith(
              color: cream,
              fontWeight: FontWeight.w600,
              letterSpacing: 0.2,
            ),
          ),
        ],
      ),
    );
  }
}
