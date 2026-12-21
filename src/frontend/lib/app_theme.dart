import 'package:flutter/material.dart';

class OnlyShroomsTheme {
  static const forest = Color(0xFF1B4332);
  static const moss = Color(0xFF2D6A4F);
  static const leaf = Color(0xFF40916C);
  static const cream = Color(0xFFF0EAD2);
  static const bark = Color(0xFF081C15);
  static const paper = Color(0xFFF6F1E4);
  static const mist = Color(0xFF74C69D);
  static const amber = Color(0xFFD4A373);
  static const clay = Color(0xFFBC6C25);
  static const rust = Color(0xFF8C4A32);
  static const inactiveFilterBackground = Color(0xFFF4D8B8);
  static const detailBarBackground = Color(0x662D6A4F);
  static const detailPanelBackground = Color(0xF2F6F1E4);
  static const glassFill = Color(0xF21B4332);
  static const hairline = Color(0x66D4A373);
  static const paperBorder = Color(0x4D2D6A4F);
  static const inkRule = Color(0x662D6A4F);

  static const uiFont = 'Outfit';
  static const displayFont = 'Fraunces';

  static const radiusSm = 3.0;
  static const radiusMd = 5.0;
  static const radiusLg = 6.0;
  static const statusBarWidth = 3.0;
  static const forageBarWidth = 5.0;

  static ThemeData light() {
    final base =
        ColorScheme.fromSeed(
          seedColor: moss,
          brightness: Brightness.light,
          primary: moss,
          onPrimary: cream,
          secondary: leaf,
          onSecondary: cream,
          surface: paper,
          onSurface: bark,
          error: rust,
          onError: cream,
        ).copyWith(
          surfaceTint: Colors.transparent,
          outline: paperBorder,
          outlineVariant: inkRule,
        );
    final shape = RoundedRectangleBorder(
      borderRadius: BorderRadius.circular(radiusSm),
    );
    return ThemeData(
      colorScheme: base,
      useMaterial3: true,
      fontFamily: uiFont,
      scaffoldBackgroundColor: Colors.transparent,
      splashFactory: InkRipple.splashFactory,
      highlightColor: moss.withValues(alpha: 0.08),
      hoverColor: moss.withValues(alpha: 0.06),
      focusColor: moss.withValues(alpha: 0.12),
      textTheme: _textTheme(bark),
      primaryTextTheme: _textTheme(cream),
      pageTransitionsTheme: const PageTransitionsTheme(
        builders: {
          TargetPlatform.android: FadeUpwardsPageTransitionsBuilder(),
          TargetPlatform.iOS: FadeUpwardsPageTransitionsBuilder(),
          TargetPlatform.macOS: FadeUpwardsPageTransitionsBuilder(),
          TargetPlatform.linux: FadeUpwardsPageTransitionsBuilder(),
          TargetPlatform.windows: FadeUpwardsPageTransitionsBuilder(),
        },
      ),
      appBarTheme: const AppBarTheme(
        backgroundColor: Colors.transparent,
        foregroundColor: cream,
        centerTitle: false,
        elevation: 0,
        scrolledUnderElevation: 0,
        surfaceTintColor: Colors.transparent,
        shadowColor: Colors.transparent,
        iconTheme: IconThemeData(color: cream),
        actionsIconTheme: IconThemeData(color: cream),
        titleTextStyle: TextStyle(
          fontFamily: displayFont,
          color: cream,
          fontSize: 20,
          fontWeight: FontWeight.w600,
          letterSpacing: -0.2,
        ),
      ),
      tabBarTheme: const TabBarThemeData(
        labelColor: cream,
        unselectedLabelColor: Color(0xCCF0EAD2),
        indicatorColor: amber,
        indicatorSize: TabBarIndicatorSize.label,
        dividerColor: Colors.transparent,
        overlayColor: WidgetStatePropertyAll(Color(0x22F0EAD2)),
        labelStyle: TextStyle(
          fontFamily: uiFont,
          fontWeight: FontWeight.w600,
          fontSize: 13,
          letterSpacing: 0.4,
        ),
        unselectedLabelStyle: TextStyle(
          fontFamily: uiFont,
          fontWeight: FontWeight.w500,
          fontSize: 13,
          letterSpacing: 0.3,
        ),
      ),
      floatingActionButtonTheme: FloatingActionButtonThemeData(
        backgroundColor: moss,
        foregroundColor: cream,
        elevation: 0,
        focusElevation: 0,
        hoverElevation: 0,
        highlightElevation: 0,
        shape: RoundedRectangleBorder(
          borderRadius: BorderRadius.circular(radiusSm),
        ),
        extendedTextStyle: const TextStyle(
          fontFamily: uiFont,
          fontWeight: FontWeight.w600,
          letterSpacing: 0.4,
        ),
      ),
      navigationBarTheme: NavigationBarThemeData(
        backgroundColor: Colors.transparent,
        indicatorColor: Colors.transparent,
        overlayColor: const WidgetStatePropertyAll(Color(0x22F0EAD2)),
        labelTextStyle: WidgetStateProperty.resolveWith((states) {
          final selected = states.contains(WidgetState.selected);
          return TextStyle(
            fontFamily: uiFont,
            color: selected ? cream : cream.withValues(alpha: 0.68),
            fontSize: 11,
            fontWeight: selected ? FontWeight.w700 : FontWeight.w500,
            letterSpacing: 0.5,
          );
        }),
        iconTheme: WidgetStateProperty.resolveWith((states) {
          final selected = states.contains(WidgetState.selected);
          return IconThemeData(
            color: selected ? cream : cream.withValues(alpha: 0.68),
          );
        }),
      ),
      inputDecorationTheme: InputDecorationTheme(
        filled: true,
        fillColor: paper,
        hintStyle: TextStyle(
          color: bark.withValues(alpha: 0.45),
          fontWeight: FontWeight.w400,
        ),
        prefixIconColor: bark,
        suffixIconColor: bark,
        border: OutlineInputBorder(
          borderRadius: BorderRadius.circular(radiusSm),
          borderSide: const BorderSide(color: paperBorder),
        ),
        enabledBorder: OutlineInputBorder(
          borderRadius: BorderRadius.circular(radiusSm),
          borderSide: const BorderSide(color: paperBorder),
        ),
        focusedBorder: OutlineInputBorder(
          borderRadius: BorderRadius.circular(radiusSm),
          borderSide: const BorderSide(color: moss, width: 1.4),
        ),
        labelStyle: const TextStyle(
          color: bark,
          fontWeight: FontWeight.w600,
          letterSpacing: 0.2,
        ),
        floatingLabelStyle: TextStyle(
          color: moss.withValues(alpha: 0.95),
          fontWeight: FontWeight.w600,
        ),
      ),
      cardTheme: CardThemeData(
        color: paper,
        elevation: 0,
        margin: EdgeInsets.zero,
        shape: RoundedRectangleBorder(
          borderRadius: BorderRadius.circular(radiusMd),
          side: const BorderSide(color: paperBorder),
        ),
      ),
      filledButtonTheme: FilledButtonThemeData(
        style: FilledButton.styleFrom(
          backgroundColor: moss,
          foregroundColor: cream,
          elevation: 0,
          shadowColor: Colors.transparent,
          shape: shape,
          textStyle: const TextStyle(
            fontFamily: uiFont,
            fontWeight: FontWeight.w600,
            letterSpacing: 0.4,
          ),
        ),
      ),
      outlinedButtonTheme: OutlinedButtonThemeData(
        style: OutlinedButton.styleFrom(
          foregroundColor: moss,
          side: const BorderSide(color: moss, width: 1.2),
          shape: shape,
          textStyle: const TextStyle(
            fontFamily: uiFont,
            fontWeight: FontWeight.w600,
            letterSpacing: 0.3,
          ),
        ),
      ),
      textButtonTheme: TextButtonThemeData(
        style: TextButton.styleFrom(
          foregroundColor: moss,
          textStyle: const TextStyle(
            fontFamily: uiFont,
            fontWeight: FontWeight.w600,
            letterSpacing: 0.2,
          ),
        ),
      ),
      chipTheme: ChipThemeData(
        backgroundColor: leaf.withValues(alpha: 0.12),
        labelStyle: const TextStyle(
          fontFamily: uiFont,
          color: bark,
          fontSize: 12,
          fontWeight: FontWeight.w600,
          letterSpacing: 0.3,
        ),
        side: const BorderSide(color: paperBorder),
        shape: RoundedRectangleBorder(
          borderRadius: BorderRadius.circular(radiusSm),
        ),
      ),
      dialogTheme: DialogThemeData(
        backgroundColor: paper,
        surfaceTintColor: Colors.transparent,
        elevation: 0,
        shape: RoundedRectangleBorder(
          borderRadius: BorderRadius.circular(radiusLg),
          side: const BorderSide(color: paperBorder),
        ),
        titleTextStyle: const TextStyle(
          fontFamily: displayFont,
          color: bark,
          fontSize: 22,
          fontWeight: FontWeight.w600,
        ),
        contentTextStyle: const TextStyle(
          fontFamily: uiFont,
          color: bark,
          fontSize: 14,
          height: 1.45,
        ),
      ),
      snackBarTheme: SnackBarThemeData(
        backgroundColor: forest,
        contentTextStyle: const TextStyle(fontFamily: uiFont, color: cream),
        behavior: SnackBarBehavior.floating,
        elevation: 0,
        shape: RoundedRectangleBorder(
          borderRadius: BorderRadius.circular(radiusSm),
          side: const BorderSide(color: hairline),
        ),
      ),
      menuTheme: MenuThemeData(
        style: MenuStyle(
          backgroundColor: const WidgetStatePropertyAll(paper),
          surfaceTintColor: const WidgetStatePropertyAll(Colors.transparent),
          elevation: const WidgetStatePropertyAll(0),
          shape: WidgetStatePropertyAll(
            RoundedRectangleBorder(
              borderRadius: BorderRadius.circular(radiusMd),
              side: const BorderSide(color: paperBorder),
            ),
          ),
        ),
      ),
      popupMenuTheme: PopupMenuThemeData(
        color: paper,
        surfaceTintColor: Colors.transparent,
        elevation: 0,
        shape: RoundedRectangleBorder(
          borderRadius: BorderRadius.circular(radiusMd),
          side: const BorderSide(color: paperBorder),
        ),
      ),
      datePickerTheme: DatePickerThemeData(
        backgroundColor: paper,
        surfaceTintColor: Colors.transparent,
        headerBackgroundColor: forest,
        headerForegroundColor: cream,
        elevation: 0,
        shape: RoundedRectangleBorder(
          borderRadius: BorderRadius.circular(radiusLg),
          side: const BorderSide(color: paperBorder),
        ),
      ),
      checkboxTheme: CheckboxThemeData(
        fillColor: WidgetStateProperty.resolveWith((states) {
          if (states.contains(WidgetState.selected)) return moss;
          return Colors.transparent;
        }),
        checkColor: const WidgetStatePropertyAll(cream),
        side: const BorderSide(color: moss, width: 1.4),
        shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(2)),
      ),
      dividerTheme: DividerThemeData(
        color: bark.withValues(alpha: 0.14),
        space: 1,
        thickness: 1,
      ),
      iconTheme: const IconThemeData(color: bark),
      primaryIconTheme: const IconThemeData(color: cream),
      canvasColor: paper,
      progressIndicatorTheme: const ProgressIndicatorThemeData(color: cream),
      textSelectionTheme: TextSelectionThemeData(
        cursorColor: moss,
        selectionColor: moss.withValues(alpha: 0.28),
        selectionHandleColor: moss,
      ),
      tooltipTheme: TooltipThemeData(
        decoration: BoxDecoration(
          color: forest,
          borderRadius: BorderRadius.circular(radiusSm),
          border: Border.all(color: hairline),
        ),
        textStyle: const TextStyle(
          fontFamily: uiFont,
          color: cream,
          fontSize: 12,
        ),
      ),
      dropdownMenuTheme: DropdownMenuThemeData(
        menuStyle: MenuStyle(
          backgroundColor: const WidgetStatePropertyAll(paper),
          surfaceTintColor: const WidgetStatePropertyAll(Colors.transparent),
          elevation: const WidgetStatePropertyAll(0),
          shape: WidgetStatePropertyAll(
            RoundedRectangleBorder(
              borderRadius: BorderRadius.circular(radiusMd),
              side: const BorderSide(color: paperBorder),
            ),
          ),
        ),
      ),
      bottomSheetTheme: BottomSheetThemeData(
        backgroundColor: paper,
        surfaceTintColor: Colors.transparent,
        modalBackgroundColor: paper,
        elevation: 0,
        shape: const RoundedRectangleBorder(
          borderRadius: BorderRadius.vertical(top: Radius.circular(radiusLg)),
        ),
        dragHandleColor: moss.withValues(alpha: 0.45),
      ),
      timePickerTheme: TimePickerThemeData(
        backgroundColor: paper,
        hourMinuteColor: paper,
        dayPeriodColor: paper,
        dialBackgroundColor: paper,
        elevation: 0,
        shape: RoundedRectangleBorder(
          borderRadius: BorderRadius.circular(radiusLg),
          side: const BorderSide(color: paperBorder),
        ),
      ),
      scrollbarTheme: ScrollbarThemeData(
        thumbColor: WidgetStatePropertyAll(cream.withValues(alpha: 0.45)),
        radius: const Radius.circular(2),
      ),
      bannerTheme: const MaterialBannerThemeData(
        backgroundColor: paper,
        contentTextStyle: TextStyle(fontFamily: uiFont, color: bark),
      ),
      listTileTheme: const ListTileThemeData(iconColor: bark, textColor: bark),
    );
  }

  static TextTheme _textTheme(Color color) {
    TextStyle display(double size, FontWeight weight) => TextStyle(
      fontFamily: displayFont,
      color: color,
      fontSize: size,
      fontWeight: weight,
      height: 1.12,
      letterSpacing: -0.35,
    );
    TextStyle ui(double size, FontWeight weight, {double height = 1.4}) =>
        TextStyle(
          fontFamily: uiFont,
          color: color,
          fontSize: size,
          fontWeight: weight,
          height: height,
        );
    return TextTheme(
      displaySmall: display(36, FontWeight.w600),
      headlineMedium: display(28, FontWeight.w600),
      headlineSmall: display(24, FontWeight.w600),
      titleLarge: display(20, FontWeight.w600),
      titleMedium: display(17, FontWeight.w600),
      titleSmall: ui(14, FontWeight.w600),
      bodyLarge: ui(16, FontWeight.w400, height: 1.45),
      bodyMedium: ui(14, FontWeight.w400, height: 1.42),
      bodySmall: ui(12, FontWeight.w400, height: 1.35),
      labelLarge: ui(14, FontWeight.w600),
      labelMedium: ui(12, FontWeight.w600),
      labelSmall: ui(11, FontWeight.w600, height: 1.2),
    );
  }
}
