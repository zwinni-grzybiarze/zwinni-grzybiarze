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
  static const inactiveFilterBackground = Color(0xFFF4D8B8);
  static const detailBarBackground = Color(0x662D6A4F);
  static const detailPanelBackground = Color(0xF2F6F1E4);
  static const glassFill = Color(0xB81B4332);
  static const hairline = Color(0x59F0EAD2);
  static const paperBorder = Color(0x332D6A4F);

  static const uiFont = 'Outfit';
  static const displayFont = 'Fraunces';

  static const radiusSm = 12.0;
  static const radiusMd = 16.0;
  static const radiusLg = 20.0;

  static ThemeData light() {
    final base = ColorScheme.fromSeed(
      seedColor: moss,
      brightness: Brightness.light,
      primary: moss,
      secondary: leaf,
      surface: paper,
      onSurface: bark,
    );
    final shape = RoundedRectangleBorder(
      borderRadius: BorderRadius.circular(radiusSm),
    );
    return ThemeData(
      colorScheme: base,
      useMaterial3: true,
      fontFamily: uiFont,
      scaffoldBackgroundColor: Colors.transparent,
      textTheme: _textTheme(bark),
      primaryTextTheme: _textTheme(cream),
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
        indicatorColor: cream,
        indicatorSize: TabBarIndicatorSize.label,
        dividerColor: Colors.transparent,
        overlayColor: WidgetStatePropertyAll(Color(0x22F0EAD2)),
        labelStyle: TextStyle(
          fontFamily: uiFont,
          fontWeight: FontWeight.w600,
          fontSize: 14,
        ),
        unselectedLabelStyle: TextStyle(
          fontFamily: uiFont,
          fontWeight: FontWeight.w500,
          fontSize: 14,
        ),
      ),
      floatingActionButtonTheme: FloatingActionButtonThemeData(
        backgroundColor: moss,
        foregroundColor: cream,
        elevation: 0,
        focusElevation: 0,
        hoverElevation: 0,
        highlightElevation: 0,
        shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(16)),
        extendedTextStyle: const TextStyle(
          fontFamily: uiFont,
          fontWeight: FontWeight.w600,
          letterSpacing: 0.1,
        ),
      ),
      navigationBarTheme: NavigationBarThemeData(
        backgroundColor: Colors.transparent,
        indicatorColor: paper,
        overlayColor: const WidgetStatePropertyAll(Color(0x22F0EAD2)),
        indicatorShape: RoundedRectangleBorder(
          borderRadius: BorderRadius.circular(12),
        ),
        labelTextStyle: WidgetStateProperty.resolveWith((states) {
          final selected = states.contains(WidgetState.selected);
          return TextStyle(
            fontFamily: uiFont,
            color: selected ? Colors.white : cream.withValues(alpha: 0.72),
            fontSize: 12,
            fontWeight: selected ? FontWeight.w700 : FontWeight.w500,
          );
        }),
        iconTheme: WidgetStateProperty.resolveWith((states) {
          final selected = states.contains(WidgetState.selected);
          return IconThemeData(
            color: selected ? bark : cream.withValues(alpha: 0.72),
          );
        }),
      ),
      inputDecorationTheme: InputDecorationTheme(
        filled: true,
        fillColor: paper.withValues(alpha: 0.96),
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
          borderSide: const BorderSide(color: moss, width: 1.5),
        ),
        labelStyle: const TextStyle(color: bark, fontWeight: FontWeight.w600),
        floatingLabelStyle: TextStyle(
          color: moss.withValues(alpha: 0.95),
          fontWeight: FontWeight.w600,
        ),
      ),
      cardTheme: CardThemeData(
        color: paper.withValues(alpha: 0.96),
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
          shape: shape,
          textStyle: const TextStyle(
            fontFamily: uiFont,
            fontWeight: FontWeight.w600,
          ),
        ),
      ),
      outlinedButtonTheme: OutlinedButtonThemeData(
        style: OutlinedButton.styleFrom(
          foregroundColor: cream,
          side: BorderSide(color: cream.withValues(alpha: 0.55)),
          shape: shape,
          textStyle: const TextStyle(
            fontFamily: uiFont,
            fontWeight: FontWeight.w600,
          ),
        ),
      ),
      textButtonTheme: TextButtonThemeData(
        style: TextButton.styleFrom(
          foregroundColor: moss,
          textStyle: const TextStyle(
            fontFamily: uiFont,
            fontWeight: FontWeight.w600,
          ),
        ),
      ),
      chipTheme: ChipThemeData(
        backgroundColor: leaf.withValues(alpha: 0.16),
        labelStyle: const TextStyle(
          fontFamily: uiFont,
          color: bark,
          fontSize: 12,
          fontWeight: FontWeight.w600,
        ),
        side: BorderSide.none,
        shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(999)),
      ),
      dialogTheme: DialogThemeData(
        backgroundColor: paper,
        surfaceTintColor: Colors.transparent,
        shape: RoundedRectangleBorder(
          borderRadius: BorderRadius.circular(radiusLg),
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
          height: 1.4,
        ),
      ),
      snackBarTheme: SnackBarThemeData(
        backgroundColor: forest,
        contentTextStyle: const TextStyle(fontFamily: uiFont, color: cream),
        behavior: SnackBarBehavior.floating,
        shape: RoundedRectangleBorder(
          borderRadius: BorderRadius.circular(radiusSm),
        ),
      ),
      menuTheme: MenuThemeData(
        style: MenuStyle(
          backgroundColor: const WidgetStatePropertyAll(paper),
          surfaceTintColor: const WidgetStatePropertyAll(Colors.transparent),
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
        shape: RoundedRectangleBorder(
          borderRadius: BorderRadius.circular(radiusMd),
        ),
      ),
      datePickerTheme: DatePickerThemeData(
        backgroundColor: paper,
        surfaceTintColor: Colors.transparent,
        headerBackgroundColor: forest,
        headerForegroundColor: cream,
        shape: RoundedRectangleBorder(
          borderRadius: BorderRadius.circular(radiusLg),
        ),
      ),
      checkboxTheme: CheckboxThemeData(
        fillColor: WidgetStateProperty.resolveWith((states) {
          if (states.contains(WidgetState.selected)) return moss;
          return Colors.transparent;
        }),
        checkColor: const WidgetStatePropertyAll(cream),
        side: const BorderSide(color: moss, width: 1.4),
      ),
      dividerTheme: DividerThemeData(
        color: bark.withValues(alpha: 0.12),
        space: 1,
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
        shape: RoundedRectangleBorder(
          borderRadius: BorderRadius.circular(radiusLg),
        ),
      ),
      scrollbarTheme: ScrollbarThemeData(
        thumbColor: WidgetStatePropertyAll(cream.withValues(alpha: 0.45)),
        radius: const Radius.circular(8),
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
      height: 1.15,
      letterSpacing: -0.3,
    );
    TextStyle ui(double size, FontWeight weight, {double height = 1.35}) =>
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
      titleLarge: ui(20, FontWeight.w600),
      titleMedium: ui(16, FontWeight.w600),
      titleSmall: ui(14, FontWeight.w600),
      bodyLarge: ui(16, FontWeight.w400),
      bodyMedium: ui(14, FontWeight.w400),
      bodySmall: ui(12, FontWeight.w400, height: 1.3),
      labelLarge: ui(14, FontWeight.w600),
      labelMedium: ui(12, FontWeight.w600),
      labelSmall: ui(11, FontWeight.w500),
    );
  }
}
