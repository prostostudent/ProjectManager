// ЛР4: клієнт чату проєкту на основі JavaScript-клієнта SignalR (@microsoft/signalr).
// Увесь текст від користувачів додається через textContent (без innerHTML), щоб унеможливити XSS.
(function () {
    'use strict';

    const root = document.getElementById('project-chat');
    if (!root || !window.signalR) return;

    const projectId = Number(root.dataset.projectId);
    const uploadUrl = root.dataset.uploadUrl;
    const maxFileSize = Number(root.dataset.maxFileSize);

    const el = {
        status: document.getElementById('chat-status'),
        alert: document.getElementById('chat-alert'),
        messages: document.getElementById('chat-messages'),
        typing: document.getElementById('chat-typing'),
        form: document.getElementById('chat-form'),
        recipient: document.getElementById('chat-recipient'),
        text: document.getElementById('chat-text'),
        send: document.getElementById('chat-send'),
        file: document.getElementById('chat-file'),
        attachment: document.getElementById('chat-attachment'),
        attachmentName: document.getElementById('chat-attachment-name'),
        attachmentClear: document.getElementById('chat-attachment-clear'),
        members: document.getElementById('chat-members'),
        onlineCount: document.getElementById('chat-online-count'),
        token: document.querySelector('#chat-form input[name="__RequestVerificationToken"]')
    };

    const state = {
        me: null,
        members: [],
        online: new Set(),
        shownIds: new Set(),
        lastDay: null,
        typing: new Map(),       // userId -> { name, timer }
        lastTypingSent: 0,
        revoked: false
    };

    // ---------- Підключення до хабу ----------
    const connection = new signalR.HubConnectionBuilder()
        .withUrl(root.dataset.hubUrl)              // автентифікація — cookie Identity
        .withAutomaticReconnect()                  // повторні спроби: 0, 2, 10, 30 с
        .configureLogging(signalR.LogLevel.Warning)
        .build();

    // Методи, які викликає сервер (IProjectChatClient).
    connection.on('ReceiveMessage', message => {
        if (message.projectId !== projectId) return;
        appendMessage(message, true);
        stopTyping(message.senderId);
    });

    connection.on('PresenceChanged', (pid, onlineUserIds) => {
        if (pid !== projectId) return;
        state.online = new Set(onlineUserIds);
        renderMembers();
    });

    connection.on('UserTyping', (pid, userId, userName) => {
        if (pid === projectId) startTyping(userId, userName);
    });

    connection.on('AccessRevoked', (pid, reason) => {
        if (pid !== projectId) return;
        state.revoked = true;
        setEnabled(false);
        setStatus('доступ закрито', 'danger');
        showError(reason);
        connection.stop();
    });

    connection.onreconnecting(() => {
        setStatus('відновлення з\'єднання…', 'warning');
        setEnabled(false);
    });

    // Після перепідключення ConnectionId новий, тож потрібно знову приєднатися до груп проєкту.
    connection.onreconnected(() => join().catch(err => showError(hubError(err))));

    connection.onclose(() => {
        if (state.revoked) return;
        setStatus('від\'єднано', 'danger');
        setEnabled(false);
    });

    async function start() {
        try {
            await connection.start();
            await join();
        } catch (err) {
            setStatus('помилка', 'danger');
            showError(hubError(err));
        }
    }

    async function join() {
        const result = await connection.invoke('JoinProject', projectId);
        state.me = result.currentUserId;
        state.members = result.members;
        state.online = new Set(result.onlineUserIds);
        renderRecipients();
        renderMembers();
        renderHistory(result.history);
        hideError();
        setStatus('онлайн', 'success');
        setEnabled(true);
        el.text.focus();
    }

    // ---------- Надсилання ----------
    el.form.addEventListener('submit', async e => {
        e.preventDefault();
        if (connection.state !== signalR.HubConnectionState.Connected) return;

        const text = el.text.value.trim();
        const file = el.file.files[0];
        const recipientId = el.recipient.value;
        if (!text && !file) return;

        hideError();
        setBusy(true);
        try {
            if (file) {
                await upload(file, text, recipientId);           // HTTP POST + розсилка через IHubContext
            } else if (recipientId) {
                await connection.invoke('SendPrivateMessage', projectId, recipientId, text);
            } else {
                await connection.invoke('SendMessage', projectId, text);
            }
            el.text.value = '';
            clearFile();
        } catch (err) {
            showError(hubError(err));
        } finally {
            setBusy(false);
            el.text.focus();
        }
    });

    async function upload(file, text, recipientId) {
        if (file.size > maxFileSize)
            throw new Error(`Файл завеликий: максимум ${Math.round(maxFileSize / 1024 / 1024)} МБ.`);

        const data = new FormData();
        data.append('projectId', projectId);
        data.append('file', file);
        data.append('text', text);
        if (recipientId) data.append('recipientId', recipientId);
        data.append('__RequestVerificationToken', el.token.value);

        const response = await fetch(uploadUrl, {
            method: 'POST',
            body: data,
            headers: { 'X-Requested-With': 'XMLHttpRequest' }
        });
        if (!response.ok) {
            let message = `Не вдалося надіслати файл (HTTP ${response.status}).`;
            try {
                const json = await response.json();
                if (json.error) message = json.error;
            } catch { /* відповідь не JSON */ }
            throw new Error(message);
        }
    }

    el.text.addEventListener('keydown', e => {
        if (e.key === 'Enter' && !e.shiftKey) {
            e.preventDefault();
            el.form.requestSubmit();
        }
    });

    // Повідомляємо інших учасників, що користувач набирає текст (не частіше ніж раз на 2 с).
    el.text.addEventListener('input', () => {
        const now = Date.now();
        if (now - state.lastTypingSent < 2000 || connection.state !== signalR.HubConnectionState.Connected) return;
        state.lastTypingSent = now;
        connection.send('Typing', projectId).catch(() => { /* не критично */ });
    });

    el.file.addEventListener('change', () => {
        const file = el.file.files[0];
        if (!file) return clearFile();
        if (file.size > maxFileSize) {
            showError(`Файл «${file.name}» завеликий: максимум ${Math.round(maxFileSize / 1024 / 1024)} МБ.`);
            return clearFile();
        }
        hideError();
        el.attachmentName.textContent = `${file.name} (${formatSize(file.size)})`;
        el.attachment.classList.remove('d-none');
    });

    el.attachmentClear.addEventListener('click', clearFile);
    el.recipient.addEventListener('change', renderMembers);

    function clearFile() {
        el.file.value = '';
        el.attachment.classList.add('d-none');
        el.attachmentName.textContent = '';
    }

    // ---------- Відображення ----------
    function renderHistory(history) {
        el.messages.replaceChildren();
        state.shownIds.clear();
        state.lastDay = null;
        if (history.length === 0) {
            el.messages.append(h('div', 'chat-empty', 'Повідомлень ще немає. Напишіть першим!'));
            return;
        }
        history.forEach(m => appendMessage(m, false));
        scrollToBottom();
    }

    function appendMessage(m, scroll) {
        if (state.shownIds.has(m.id)) return;
        state.shownIds.add(m.id);
        el.messages.querySelector('.chat-empty')?.remove();

        const sentAt = new Date(m.sentAt);
        const day = sentAt.toLocaleDateString('uk-UA');
        if (day !== state.lastDay) {
            state.lastDay = day;
            const divider = h('div', 'chat-day');
            divider.append(h('span', null, sentAt.toLocaleDateString('uk-UA', { day: 'numeric', month: 'long', year: 'numeric' })));
            el.messages.append(divider);
        }

        const mine = m.senderId === state.me;
        const wrap = h('div', 'chat-msg' + (mine ? ' mine' : '') + (m.recipientId ? ' private' : ''));
        wrap.append(h('span', 'avatar avatar-sm', initials(m.senderName)));

        const bubble = h('div', 'chat-bubble');
        const meta = h('div', 'chat-meta');
        meta.append(h('strong', null, mine ? 'Ви' : m.senderName));
        if (m.recipientId) {
            const badge = h('span', 'badge text-bg-warning');
            badge.append(icon('bi-lock-fill'), document.createTextNode(' приватно → ' + (mine ? m.recipientName : 'вам')));
            meta.append(badge);
        }
        const time = h('time', null, sentAt.toLocaleTimeString('uk-UA', { hour: '2-digit', minute: '2-digit' }));
        time.dateTime = m.sentAt;
        time.title = sentAt.toLocaleString('uk-UA');
        meta.append(time);
        bubble.append(meta);

        if (m.text) bubble.append(h('div', 'chat-text', m.text));
        if (m.attachment) bubble.append(renderAttachment(m.attachment));

        wrap.append(bubble);
        el.messages.append(wrap);
        if (scroll) scrollToBottom();
    }

    function renderAttachment(a) {
        if (a.isImage) {
            const link = h('a');
            link.href = a.url;
            link.target = '_blank';
            link.rel = 'noopener';
            link.title = `${a.fileName} (${formatSize(a.size)})`;
            const img = h('img', 'chat-image');
            img.src = a.url;
            img.alt = a.fileName;
            img.addEventListener('load', scrollToBottom, { once: true });
            link.append(img);
            return link;
        }
        const link = h('a', 'chat-file');
        link.href = a.url;
        link.append(icon('bi-file-earmark-arrow-down'), h('span', null, a.fileName), h('small', 'text-muted', formatSize(a.size)));
        return link;
    }

    function renderRecipients() {
        const current = el.recipient.value;
        el.recipient.replaceChildren(new Option('Усім учасникам проєкту', ''));
        state.members
            .filter(m => m.userId !== state.me)
            .forEach(m => el.recipient.append(new Option(`Приватно: ${m.name}`, m.userId)));
        el.recipient.value = state.members.some(m => m.userId === current) ? current : '';
    }

    function renderMembers() {
        el.members.replaceChildren();
        const sorted = [...state.members].sort((a, b) =>
            (state.online.has(b.userId) - state.online.has(a.userId)) || a.name.localeCompare(b.name, 'uk'));

        for (const m of sorted) {
            const online = state.online.has(m.userId);
            const isMe = m.userId === state.me;
            const li = h('li', 'list-group-item d-flex align-items-center gap-2');
            if (el.recipient.value === m.userId) li.classList.add('active-recipient');
            li.title = online ? 'онлайн' : 'не в мережі';

            const info = h('div', 'small flex-grow-1 overflow-hidden');
            info.append(h('div', 'fw-semibold text-truncate', m.name + (isMe ? ' (ви)' : '')));
            info.append(h('div', 'text-muted text-truncate', m.projectRole));
            li.append(h('span', 'presence-dot' + (online ? ' online' : '')), h('span', 'avatar avatar-sm', m.initials), info);

            if (!isMe) {
                li.addEventListener('click', () => {
                    el.recipient.value = el.recipient.value === m.userId ? '' : m.userId;
                    renderMembers();
                    el.text.focus();
                });
            }
            el.members.append(li);
        }
        el.onlineCount.textContent = state.members.filter(m => state.online.has(m.userId)).length;
    }

    function startTyping(userId, userName) {
        const existing = state.typing.get(userId);
        if (existing) clearTimeout(existing.timer);
        state.typing.set(userId, { name: userName, timer: setTimeout(() => stopTyping(userId), 3500) });
        renderTyping();
    }

    function stopTyping(userId) {
        const existing = state.typing.get(userId);
        if (!existing) return;
        clearTimeout(existing.timer);
        state.typing.delete(userId);
        renderTyping();
    }

    function renderTyping() {
        const names = [...state.typing.values()].map(t => t.name);
        el.typing.textContent = names.length === 0 ? ''
            : names.length === 1 ? `${names[0]} набирає повідомлення…`
            : `${names.join(', ')} набирають повідомлення…`;
    }

    // ---------- Допоміжні функції ----------
    function setEnabled(enabled) {
        [el.text, el.send, el.recipient, el.file].forEach(x => x.disabled = !enabled);
    }

    function setBusy(busy) {
        el.send.disabled = busy;
        el.send.replaceChildren(busy ? h('span', 'spinner-border spinner-border-sm') : icon('bi-send'));
    }

    function setStatus(text, color) {
        el.status.textContent = text;
        el.status.className = `badge text-bg-${color}`;
    }

    function showError(message) {
        el.alert.textContent = message;
        el.alert.classList.remove('d-none');
    }

    function hideError() {
        el.alert.classList.add('d-none');
    }

    // Повідомлення HubException приходить як "... HubException: <текст>".
    function hubError(err) {
        const message = (err && err.message) || String(err);
        const i = message.indexOf('HubException:');
        return i >= 0 ? message.slice(i + 'HubException:'.length).trim() : message;
    }

    function scrollToBottom() {
        el.messages.scrollTop = el.messages.scrollHeight;
    }

    function h(tag, className, text) {
        const node = document.createElement(tag);
        if (className) node.className = className;
        if (text !== undefined && text !== null) node.textContent = text;
        return node;
    }

    function icon(name) {
        return h('i', `bi ${name}`);
    }

    function initials(name) {
        return (name || '?').split(/\s+/).filter(Boolean).slice(0, 2).map(p => p[0].toUpperCase()).join('');
    }

    function formatSize(bytes) {
        if (bytes < 1024) return `${bytes} Б`;
        if (bytes < 1024 * 1024) return `${(bytes / 1024).toFixed(1)} КБ`;
        return `${(bytes / 1024 / 1024).toFixed(1)} МБ`;
    }

    start();
})();
