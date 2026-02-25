function setText(id, text) {
    const el = document.getElementById(id);
    if (el) el.textContent = text || '';
}

document.addEventListener('DOMContentLoaded', () => {
    const btn = document.getElementById('logout-btn');
    if (!btn) return;

    btn.addEventListener('click', async () => {
        setText('logout-error', '');

        try {
            const res = await fetch('/api/auth/logout', {
                method: 'POST',
                credentials: 'include'
            });

            if (!res.ok) {
                const txt = await res.text().catch(() => '');
                setText('logout-error', txt || ('Помилка виходу. Код: ' + res.status));
                return;
            }

            // после выхода перекидываем на главную или на login
            window.location.href = '../index.html';
        } catch (e) {
            console.error(e);
            setText('logout-error', 'Не вдалося підключитися до сервера. Спробуйте пізніше.');
        }
    });
});