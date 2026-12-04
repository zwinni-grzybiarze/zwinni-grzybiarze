/// Thin user object until BE contract is agreed (#40).
class Grzybiarz {
  const Grzybiarz({
    required this.id,
    required this.imie,
    required this.nazwisko,
    this.email,
    this.pendingEmail,
    this.rola = 'Uzytkownik',
    this.isGoogleAccount = false,
    this.fields = const {},
  });

  final String id;
  final String imie;
  final String nazwisko;
  final String? email;
  final String? pendingEmail;
  final String rola;
  final bool isGoogleAccount;
  final Map<String, dynamic> fields;

  bool get isAdmin => rola == 'Admin';

  String get roleLabel => formatRole(rola);

  static String formatRole(String rola) =>
      rola == 'Admin' ? 'Administrator' : 'Użytkownik';

  String get displayName {
    final name = '$imie $nazwisko'.trim();
    if (name.isNotEmpty) return name;
    if (email != null && email!.isNotEmpty) return email!;
    return 'Grzybiarz';
  }

  factory Grzybiarz.fromJson(Map<String, dynamic> json) {
    final id = (json['grzybiarzId'] ?? json['id']).toString();
    final rest = Map<String, dynamic>.from(json)
      ..remove('grzybiarzId')
      ..remove('id')
      ..remove('imie')
      ..remove('nazwisko')
      ..remove('email');
    final pendingEmail = json['pendingEmail'] as String?;
    final rola = (json['rola'] as String?) ?? 'Uzytkownik';
    final isGoogleAccount = json['isGoogleAccount'] == true;
    rest
      ..remove('pendingEmail')
      ..remove('rola')
      ..remove('isGoogleAccount');
    return Grzybiarz(
      id: id,
      imie: (json['imie'] as String?) ?? '',
      nazwisko: (json['nazwisko'] as String?) ?? '',
      email: json['email'] as String?,
      pendingEmail: pendingEmail,
      rola: rola,
      isGoogleAccount: isGoogleAccount,
      fields: rest,
    );
  }

  Map<String, dynamic> toJson() => {
    'grzybiarzId': id,
    'imie': imie,
    'nazwisko': nazwisko,
    if (email != null) 'email': email,
    if (pendingEmail != null) 'pendingEmail': pendingEmail,
    'rola': rola,
    'isGoogleAccount': isGoogleAccount,
    ...fields,
  };
}
