function setText(id, text) {
    const el = document.getElementById(id);
    if (el) el.textContent = text || '';
}

async function getMe() {
    const res = await fetch('/api/auth/me', { credentials: 'include' });
    return res.ok ? await res.json() : { isAuthenticated: false };
}

document.addEventListener('DOMContentLoaded', async () => {
    setText('profile-error', '');

    const me = await getMe();

    if (!me.isAuthenticated) {
        // не залогінений — на сторінку входу
        window.location.href = '/pages/login.html';
        return;
    }

    setText('profile-login', me.login || '—');
    setText('profile-role', me.role || '—');

    const btn = document.getElementById('logout-btn');
    if (!btn) return;

    btn.addEventListener('click', async () => {
        setText('profile-error', '');

        try {
            const res = await fetch('/api/auth/logout', {
                method: 'POST',
                credentials: 'include'
            });

            if (!res.ok) {
                const txt = await res.text().catch(() => '');
                setText('profile-error', txt || ('Помилка виходу. Код: ' + res.status));
                return;
            }

            // після виходу — на головну
            window.location.href = '/index.html';
        } catch (e) {
            console.error(e);
            setText('profile-error', 'Не вдалося підключитися до сервера. Спробуйте пізніше.');
        }
    });
});