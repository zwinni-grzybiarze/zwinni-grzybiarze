import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:onlyshrooms/app_theme.dart';
import 'package:onlyshrooms/core/navigation.dart';
import 'package:onlyshrooms/core/responsive.dart';
import 'package:onlyshrooms/core/user_facing_error.dart';
import 'package:onlyshrooms/data/logs/logs_repository.dart';

class LogViewerPage extends ConsumerStatefulWidget {
  const LogViewerPage({
    super.key,
    required this.year,
    required this.month,
    required this.day,
    required this.source,
  });

  final String year;
  final String month;
  final String day;
  final String source;

  @override
  ConsumerState<LogViewerPage> createState() => _LogViewerPageState();
}

class _LogViewerPageState extends ConsumerState<LogViewerPage> {
  late Future<LogView> _future;

  @override
  void initState() {
    super.initState();
    _future = _load();
  }

  Future<LogView> _load() {
    return ref.read(logsRepositoryProvider).view(
          year: widget.year,
          month: widget.month,
          day: widget.day,
          source: widget.source,
        );
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(
        backgroundColor: OnlyShroomsTheme.forest,
        foregroundColor: Colors.white,
        elevation: 0,
        scrolledUnderElevation: 0,
        surfaceTintColor: Colors.transparent,
        shadowColor: Colors.transparent,
        leading: BackButton(
          onPressed: () => popOrGo(context, '/zarzadzanie'),
        ),
        title: Text('${widget.source}.log  ${widget.year}-${widget.month}-${widget.day}'),
      ),
      body: AdaptivePage(
        child: FutureBuilder<LogView>(
          future: _future,
          builder: (context, snapshot) {
            if (snapshot.connectionState != ConnectionState.done) {
              return const Center(
                child: CircularProgressIndicator(color: OnlyShroomsTheme.cream),
              );
            }
            if (snapshot.hasError) {
              return Center(
                child: Text(
                  formatUserFacingError(
                    snapshot.error!,
                    prefix: 'Nie udało się wczytać logu.',
                  ),
                  style: const TextStyle(color: OnlyShroomsTheme.cream),
                  textAlign: TextAlign.center,
                ),
              );
            }

            final view = snapshot.data!;
            return Column(
              crossAxisAlignment: CrossAxisAlignment.stretch,
              children: [
                if (view.truncated)
                  const Padding(
                    padding: EdgeInsets.only(bottom: 8),
                    child: Text(
                      'Pokazano końcówkę pliku. Pełną treść można pobrać.',
                      style: TextStyle(color: OnlyShroomsTheme.cream),
                    ),
                  ),
                Expanded(
                  child: Card(
                    color: Colors.white.withValues(alpha: 0.92),
                    elevation: 0,
                    child: SingleChildScrollView(
                      padding: const EdgeInsets.all(12),
                      child: SelectableText(
                        view.content.isEmpty ? 'Plik jest pusty.' : view.content,
                        style: const TextStyle(
                          fontFamily: 'monospace',
                          color: OnlyShroomsTheme.bark,
                          fontSize: 12,
                        ),
                      ),
                    ),
                  ),
                ),
              ],
            );
          },
        ),
      ),
    );
  }
}
