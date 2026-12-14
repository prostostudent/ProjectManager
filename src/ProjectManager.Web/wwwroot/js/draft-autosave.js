// ЛР2: автоматичне збереження даних форми в сесію під час введення.
// Форма позначається атрибутом data-draft-url (адреса дії SaveDraft контролера).
(function () {
    'use strict';

    document.querySelectorAll('form[data-draft-url]').forEach(function (form) {
        var url = form.getAttribute('data-draft-url');
        var status = form.querySelector('[data-draft-status]');
        var timer = null;
        var lastPayload = null;

        function setStatus(html, cls) {
            if (!status) return;
            status.className = 'small ms-auto ' + (cls || 'text-muted');
            status.innerHTML = html;
        }

        async function save() {
            var data = new FormData(form);
            var payload = new URLSearchParams(data).toString();
            if (payload === lastPayload) return; // нічого не змінилося

            setStatus('<span class="spinner-border spinner-border-sm"></span> Збереження чернетки…');
            try {
                var response = await fetch(url, {
                    method: 'POST',
                    body: data,
                    headers: { 'X-Requested-With': 'XMLHttpRequest' }
                });
                if (!response.ok) throw new Error(response.status);
                var json = await response.json();
                lastPayload = payload;
                setStatus('<i class="bi bi-journal-check"></i> Чернетку збережено в сесії о ' + json.savedAt, 'text-success');
            } catch (e) {
                setStatus('<i class="bi bi-exclamation-triangle"></i> Не вдалося зберегти чернетку', 'text-danger');
            }
        }

        function schedule() {
            clearTimeout(timer);
            timer = setTimeout(save, 800);
        }

        // Початковий стан форми (щоб не зберігати незмінені дані).
        lastPayload = new URLSearchParams(new FormData(form)).toString();

        form.addEventListener('input', schedule);
        form.addEventListener('change', schedule);
    });
})();
