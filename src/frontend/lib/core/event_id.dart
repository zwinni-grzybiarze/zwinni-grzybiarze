import 'dart:math';

final _hex = RegExp(r'^[0-9A-Fa-f]{8}$');
final _random = Random.secure();

bool isEventId(String? value) => value != null && _hex.hasMatch(value);

String createEventId() {
  final value = _random.nextInt(0x100000000);
  return value.toRadixString(16).padLeft(8, '0').toUpperCase();
}

String normalizeEventId(String? value) =>
    isEventId(value) ? value!.toUpperCase() : createEventId();
