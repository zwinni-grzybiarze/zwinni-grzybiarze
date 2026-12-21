import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:onlyshrooms/app_theme.dart';
import 'package:onlyshrooms/core/responsive.dart';
import 'package:onlyshrooms/domain/chat_message.dart';
import 'package:onlyshrooms/features/auth/auth_controller.dart';
import 'package:onlyshrooms/features/chat/chat_controller.dart';
import 'package:onlyshrooms/ui/forest_chrome.dart';

class ChatPage extends ConsumerStatefulWidget {
  const ChatPage({super.key});

  @override
  ConsumerState<ChatPage> createState() => _ChatPageState();
}

class _ChatPageState extends ConsumerState<ChatPage> {
  final _inputCtrl = TextEditingController();
  final _inputFocus = FocusNode();
  final _scrollCtrl = ScrollController();
  int _lastMessageCount = 0;

  @override
  void dispose() {
    _inputCtrl.dispose();
    _inputFocus.dispose();
    _scrollCtrl.dispose();
    super.dispose();
  }

  void _scrollToBottom() {
    WidgetsBinding.instance.addPostFrameCallback((_) {
      if (!_scrollCtrl.hasClients) return;
      _scrollCtrl.animateTo(
        _scrollCtrl.position.maxScrollExtent,
        duration: const Duration(milliseconds: 200),
        curve: Curves.easeOut,
      );
    });
  }

  void _keepInputFocus() {
    WidgetsBinding.instance.addPostFrameCallback((_) {
      if (mounted) _inputFocus.requestFocus();
    });
  }

  Future<void> _send() async {
    final ctrl = ref.read(chatControllerProvider);
    if (ctrl.sending || !ctrl.connected) return;
    final text = _inputCtrl.text;
    final ok = await ref.read(chatControllerProvider.notifier).send(text);
    if (ok) _inputCtrl.clear();
    _keepInputFocus();
  }

  @override
  Widget build(BuildContext context) {
    final ctrl = ref.watch(chatControllerProvider);
    final currentUserId = ref.watch(authControllerProvider).user?.id;

    if (ctrl.messages.length != _lastMessageCount) {
      _lastMessageCount = ctrl.messages.length;
      _scrollToBottom();
    }

    return Scaffold(
      body: AdaptivePage(
        maxWidth: context.chatMaxWidth,
        child: Column(
          children: [
            if (ctrl.error != null)
              Padding(
                padding: const EdgeInsets.only(bottom: 8),
                child: PaperPanel(
                  padding: const EdgeInsets.symmetric(
                    horizontal: 14,
                    vertical: 10,
                  ),
                  child: Row(
                    children: [
                      Icon(
                        Icons.wifi_off_outlined,
                        size: 18,
                        color: Theme.of(context).colorScheme.error,
                      ),
                      const SizedBox(width: 10),
                      Expanded(
                        child: Text(
                          ctrl.error!,
                          style: Theme.of(context).textTheme.bodySmall
                              ?.copyWith(color: OnlyShroomsTheme.bark),
                        ),
                      ),
                      TextButton(
                        onPressed: () =>
                            ref.read(chatControllerProvider.notifier).start(),
                        child: const Text('Ponów'),
                      ),
                    ],
                  ),
                ),
              ),
            Expanded(
              child: ctrl.loading && ctrl.messages.isEmpty
                  ? const Center(child: CircularProgressIndicator())
                  : ctrl.messages.isEmpty
                  ? const EmptyForestMessage(
                      'Brak wiadomości',
                      icon: Icons.chat_bubble_outline,
                    )
                  : ListView.builder(
                      controller: _scrollCtrl,
                      padding: const EdgeInsets.symmetric(vertical: 8),
                      itemCount: ctrl.messages.length,
                      itemBuilder: (context, index) {
                        final message = ctrl.messages[index];
                        final mine = _isMine(currentUserId, message.senderId);
                        return _ChatBubble(message: message, mine: mine);
                      },
                    ),
            ),
            if (!ctrl.connected && !ctrl.loading && ctrl.error == null)
              Padding(
                padding: const EdgeInsets.only(bottom: 6),
                child: Row(
                  mainAxisAlignment: MainAxisAlignment.center,
                  children: [
                    Container(
                      width: 8,
                      height: 8,
                      decoration: const BoxDecoration(
                        color: OnlyShroomsTheme.amber,
                        shape: BoxShape.circle,
                      ),
                    ),
                    const SizedBox(width: 6),
                    Text(
                      'Łączenie z czatem…',
                      style: Theme.of(context).textTheme.labelSmall?.copyWith(
                        color: OnlyShroomsTheme.cream.withValues(alpha: 0.85),
                      ),
                    ),
                  ],
                ),
              ),
            SafeArea(
              child: Padding(
                padding: const EdgeInsets.only(top: 4, bottom: 4),
                child: DecoratedBox(
                  decoration: BoxDecoration(
                    color: OnlyShroomsTheme.paper,
                    borderRadius: BorderRadius.circular(
                      OnlyShroomsTheme.radiusLg,
                    ),
                    border: Border.all(color: OnlyShroomsTheme.paperBorder),
                  ),
                  child: Padding(
                    padding: const EdgeInsets.all(8),
                    child: Row(
                      crossAxisAlignment: CrossAxisAlignment.end,
                      children: [
                        Expanded(
                          child: ListenableBuilder(
                            listenable: _inputFocus,
                            builder: (context, child) {
                              final focused = _inputFocus.hasFocus;
                              return ConstrainedBox(
                                constraints: const BoxConstraints(
                                  minHeight: 48,
                                ),
                                child: DecoratedBox(
                                  decoration: BoxDecoration(
                                    color: OnlyShroomsTheme.paper.withValues(
                                      alpha: 0.96,
                                    ),
                                    borderRadius: BorderRadius.circular(
                                      OnlyShroomsTheme.radiusSm,
                                    ),
                                    border: Border.all(
                                      color: focused
                                          ? OnlyShroomsTheme.moss
                                          : OnlyShroomsTheme.paperBorder,
                                      width: focused ? 1.5 : 1,
                                    ),
                                  ),
                                  child: child,
                                ),
                              );
                            },
                            child: Center(
                              heightFactor: 1,
                              child: TextField(
                                controller: _inputCtrl,
                                focusNode: _inputFocus,
                                minLines: 1,
                                maxLines: 4,
                                textInputAction: TextInputAction.send,
                                onSubmitted: (_) => _send(),
                                decoration: const InputDecoration(
                                  hintText: 'Napisz wiadomość…',
                                  isDense: true,
                                  filled: false,
                                  border: InputBorder.none,
                                  enabledBorder: InputBorder.none,
                                  focusedBorder: InputBorder.none,
                                  contentPadding: EdgeInsets.symmetric(
                                    horizontal: 14,
                                    vertical: 12,
                                  ),
                                ),
                              ),
                            ),
                          ),
                        ),
                        const SizedBox(width: 8),
                        SizedBox(
                          width: 48,
                          height: 48,
                          child: IconButton.filled(
                            tooltip: 'Wyślij',
                            onPressed: ctrl.sending || !ctrl.connected
                                ? null
                                : _send,
                            style: IconButton.styleFrom(
                              padding: EdgeInsets.zero,
                              minimumSize: const Size(48, 48),
                              tapTargetSize: MaterialTapTargetSize.shrinkWrap,
                              backgroundColor: OnlyShroomsTheme.moss,
                              foregroundColor: OnlyShroomsTheme.cream,
                              shape: RoundedRectangleBorder(
                                borderRadius: BorderRadius.circular(
                                  OnlyShroomsTheme.radiusSm,
                                ),
                              ),
                            ),
                            icon: ctrl.sending
                                ? const SizedBox(
                                    width: 18,
                                    height: 18,
                                    child: CircularProgressIndicator(
                                      strokeWidth: 2,
                                    ),
                                  )
                                : const Icon(Icons.send),
                          ),
                        ),
                      ],
                    ),
                  ),
                ),
              ),
            ),
          ],
        ),
      ),
    );
  }
}

bool _isMine(String? currentUserId, String senderId) {
  if (currentUserId == null ||
      currentUserId.isEmpty ||
      currentUserId == 'pending' ||
      senderId.isEmpty) {
    return false;
  }
  return currentUserId.trim() == senderId.trim();
}

class _ChatBubble extends StatelessWidget {
  const _ChatBubble({required this.message, required this.mine});

  final ChatMessage message;
  final bool mine;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final bg = mine
        ? OnlyShroomsTheme.moss.withValues(alpha: 0.92)
        : OnlyShroomsTheme.paper.withValues(alpha: 0.96);
    final fg = mine ? OnlyShroomsTheme.cream : OnlyShroomsTheme.bark;
    final radius = BorderRadius.circular(OnlyShroomsTheme.radiusMd);

    final time =
        '${message.sentAt.toLocal().hour.toString().padLeft(2, '0')}:${message.sentAt.toLocal().minute.toString().padLeft(2, '0')}';

    return Align(
      alignment: mine ? Alignment.centerRight : Alignment.centerLeft,
      child: LayoutBuilder(
        builder: (context, constraints) => ConstrainedBox(
          constraints: BoxConstraints(maxWidth: constraints.maxWidth * 0.78),
          child: Container(
            margin: EdgeInsets.only(
              top: 4,
              bottom: 4,
              left: mine ? 40 : 0,
              right: mine ? 0 : 40,
            ),
            padding: const EdgeInsets.symmetric(horizontal: 12, vertical: 8),
            decoration: BoxDecoration(
              color: bg,
              borderRadius: radius,
              border: Border.all(
                color: mine
                    ? OnlyShroomsTheme.moss
                    : OnlyShroomsTheme.paperBorder,
              ),
            ),
            child: Column(
              crossAxisAlignment: mine
                  ? CrossAxisAlignment.end
                  : CrossAxisAlignment.start,
              children: [
                if (!mine)
                  Text(
                    message.senderName.isEmpty
                        ? 'Nieznany'
                        : message.senderName,
                    style: theme.textTheme.labelMedium?.copyWith(
                      color: fg.withValues(alpha: 0.85),
                      fontWeight: FontWeight.w600,
                    ),
                  ),
                Text(
                  message.body,
                  style: theme.textTheme.bodyMedium?.copyWith(color: fg),
                ),
                const SizedBox(height: 2),
                Text(
                  time,
                  style: theme.textTheme.labelSmall?.copyWith(
                    color: fg.withValues(alpha: 0.65),
                  ),
                ),
              ],
            ),
          ),
        ),
      ),
    );
  }
}
