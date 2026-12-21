import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';

bool _equalsIgnoreCase(String? value, String expected) =>
    value != null && value.toLowerCase() == expected.toLowerCase();

String? _widgetText(Widget widget) {
  if (widget is Text) {
    return widget.data ?? widget.textSpan?.toPlainText();
  }
  if (widget is RichText) {
    return widget.text.toPlainText();
  }
  return null;
}

/// Finds visible text matching [text] without requiring the same letter case.
Finder findTextIgnoreCase(
  String text, {
  bool findRichText = false,
  bool skipOffstage = true,
}) {
  return find.byWidgetPredicate(
    (widget) {
      if (widget is Text) {
        return _equalsIgnoreCase(_widgetText(widget), text);
      }
      if (findRichText && widget is RichText) {
        return _equalsIgnoreCase(_widgetText(widget), text);
      }
      return false;
    },
    skipOffstage: skipOffstage,
    description: 'text "$text" ignoring case',
  );
}

/// Finds a widget of [widgetType] that contains [text], ignoring letter case.
Finder findWidgetWithTextIgnoreCase(
  Type widgetType,
  String text, {
  bool skipOffstage = true,
}) {
  return find.ancestor(
    of: findTextIgnoreCase(text, skipOffstage: skipOffstage),
    matching: find.byType(widgetType, skipOffstage: skipOffstage),
  );
}
