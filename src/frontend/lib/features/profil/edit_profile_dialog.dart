import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:onlyshrooms/core/user_facing_error.dart';
import 'package:onlyshrooms/domain/grzybiarz.dart';
import 'package:onlyshrooms/features/auth/auth_controller.dart';

class EditProfileDialog extends ConsumerStatefulWidget {
  const EditProfileDialog({super.key, required this.user});

  final Grzybiarz user;

  @override
  ConsumerState<EditProfileDialog> createState() => _EditProfileDialogState();
}

class _EditProfileDialogState extends ConsumerState<EditProfileDialog> {
  final _formKey = GlobalKey<FormState>();
  late final TextEditingController _imie;
  late final TextEditingController _nazwisko;
  late final TextEditingController _email;
  bool _saving = false;
  String? _error;

  @override
  void initState() {
    super.initState();
    _imie = TextEditingController(text: widget.user.imie);
    _nazwisko = TextEditingController(text: widget.user.nazwisko);
    _email = TextEditingController(text: widget.user.email ?? '');
  }

  @override
  void dispose() {
    _imie.dispose();
    _nazwisko.dispose();
    _email.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    return AlertDialog(
      title: const Text('Edytuj profil'),
      content: Form(
        key: _formKey,
        child: SingleChildScrollView(
          padding: const EdgeInsets.only(top: 6),
          child: Column(
            mainAxisSize: MainAxisSize.min,
            children: [
              TextFormField(
                controller: _imie,
                decoration: const InputDecoration(labelText: 'Imię'),
                validator: _required,
              ),
              const SizedBox(height: 16),
              TextFormField(
                controller: _nazwisko,
                decoration: const InputDecoration(labelText: 'Nazwisko'),
                validator: _required,
              ),
              const SizedBox(height: 16),
              TextFormField(
                controller: _email,
                enabled: !widget.user.isGoogleAccount,
                keyboardType: TextInputType.emailAddress,
                decoration: const InputDecoration(labelText: 'E-mail'),
                validator: widget.user.isGoogleAccount ? null : _validateEmail,
              ),
              if (widget.user.isGoogleAccount)
                const Padding(
                  padding: EdgeInsets.only(top: 8),
                  child: Text(
                    'Adresu konta powiązanego z Google nie można zmienić.',
                  ),
                ),
              if (widget.user.pendingEmail != null)
                Padding(
                  padding: const EdgeInsets.only(top: 8),
                  child: Text(
                    'Oczekujące potwierdzenie: ${widget.user.pendingEmail}',
                  ),
                ),
              if (_error != null)
                Padding(
                  padding: const EdgeInsets.only(top: 12),
                  child: Text(
                    _error!,
                    style: TextStyle(
                      color: Theme.of(context).colorScheme.error,
                    ),
                  ),
                ),
            ],
          ),
        ),
      ),
      actions: [
        TextButton(
          onPressed: _saving ? null : () => Navigator.pop(context),
          child: const Text('Anuluj'),
        ),
        FilledButton(
          onPressed: _saving ? null : _save,
          child: _saving
              ? const SizedBox(
                  width: 18,
                  height: 18,
                  child: CircularProgressIndicator(strokeWidth: 2),
                )
              : const Text('Zapisz'),
        ),
      ],
    );
  }

  String? _required(String? value) =>
      value == null || value.trim().isEmpty ? 'To pole jest wymagane.' : null;

  String? _validateEmail(String? value) {
    if (value == null || value.trim().isEmpty) return 'E-mail jest wymagany.';
    if (!RegExp(r'^[^@\s]+@[^@\s]+\.[^@\s]+$').hasMatch(value.trim())) {
      return 'Podaj poprawny adres e-mail.';
    }
    return null;
  }

  Future<void> _save() async {
    if (!_formKey.currentState!.validate()) return;

    setState(() {
      _saving = true;
      _error = null;
    });
    try {
      await ref
          .read(authControllerProvider.notifier)
          .updateProfile(
            imie: _imie.text.trim(),
            nazwisko: _nazwisko.text.trim(),
            email: widget.user.isGoogleAccount ? null : _email.text.trim(),
          );
      if (mounted) Navigator.pop(context, true);
    } catch (error) {
      if (mounted) {
        setState(() {
          _error = formatUserFacingError(error);
          _saving = false;
        });
      }
    }
  }
}
