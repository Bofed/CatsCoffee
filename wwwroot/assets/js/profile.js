function setText(id, text) {
    const el = document.getElementById(id);
    if (!el) return;

    const val = (text || '').trim();
    el.textContent = val;
    el.style.display = val ? 'block' : 'none';
}

function setModalOpen(id, open) {
    const m = document.getElementById(id);
    if (!m) return;
    m.classList.toggle('open', open);
    m.setAttribute('aria-hidden', open ? 'false' : 'true');
}

async function getMe() {
    const res = await fetch('/api/auth/me', { credentials: 'include' });
    return res.ok ? await res.json() : { isAuthenticated: false };
}

function toDateInputValue(isoOrNull) {
    if (!isoOrNull) return '';
    const d = new Date(isoOrNull);
    if (Number.isNaN(d.getTime())) return '';
    // yyyy-mm-dd
    const yyyy = d.getFullYear();
    const mm = String(d.getMonth() + 1).padStart(2, '0');
    const dd = String(d.getDate()).padStart(2, '0');
    return `${yyyy}-${mm}-${dd}`;
}

async function changePassword(oldPassword, newPassword) {
    const res = await fetch('/api/auth/change-password', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        credentials: 'include',
        body: JSON.stringify({ oldPassword, newPassword })
    });

    if (res.status === 401) {
        window.location.href = '/pages/login.html';
        return { ok: false, redirected: true };
    }

    if (!res.ok) {
        const txt = await res.text().catch(() => '');
        return { ok: false, error: txt || ('Помилка. Код: ' + res.status) };
    }

    return { ok: true };
}

function wirePasswordModal() {
    const modal = document.getElementById('password-modal');
    const openBtn = document.getElementById('change-password-btn');
    const closeBtn = document.getElementById('password-close');
    const cancelBtn = document.getElementById('cancel-password-btn');
    const saveBtn = document.getElementById('save-password-btn');

    if (!modal) console.warn('[profile] password-modal not found');
    if (!openBtn) console.warn('[profile] change-password-btn not found');
    if (!saveBtn) console.warn('[profile] save-password-btn not found');

    if (!modal || !openBtn || !saveBtn) return;

    const close = () => setModalOpen('password-modal', false);

    openBtn.addEventListener('click', () => {
        setText('password-error', '');
        setText('password-success', '');
        // очистим поля
        const ids = ['oldPassword', 'newPassword', 'newPassword2'];
        ids.forEach(id => { const el = document.getElementById(id); if (el) el.value = ''; });

        setModalOpen('password-modal', true);
    });

    closeBtn?.addEventListener('click', close);
    cancelBtn?.addEventListener('click', close);

    // Закрытие по клику на фон
    modal.addEventListener('click', (e) => {
        if (e.target === modal) close();
    });

    // "глазик"
    modal.querySelectorAll('.eye-btn[data-eye]').forEach(btn => {
        btn.addEventListener('click', () => {
            const id = btn.getAttribute('data-eye');
            const input = id ? document.getElementById(id) : null;
            if (!input) return;
            input.type = input.type === 'password' ? 'text' : 'password';
        });
    });

    saveBtn.addEventListener('click', async () => {
        console.log('[profile] save-password click');

        setText('password-error', '');
        setText('password-success', '');

        const oldPassword = document.getElementById('oldPassword')?.value ?? '';
        const newPassword = document.getElementById('newPassword')?.value ?? '';
        const newPassword2 = document.getElementById('newPassword2')?.value ?? '';

        if (!oldPassword.trim()) return setText('password-error', 'Вкажіть старий пароль.');
        if (newPassword.trim().length < 6) return setText('password-error', 'Новий пароль має бути мінімум 6 символів.');
        if (newPassword !== newPassword2) return setText('password-error', 'Паролі не співпадають.');

        // блокируем кнопку на время запроса
        saveBtn.disabled = true;

        try {
            const res = await fetch('/api/auth/change-password', {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                credentials: 'include',
                body: JSON.stringify({ oldPassword, newPassword })
            });

            if (res.status === 401) {
                window.location.href = '/pages/login.html';
                return;
            }

            if (!res.ok) {
                const txt = await res.text().catch(() => '');
                setText('password-error', txt || ('Помилка. Код: ' + res.status));
                return;
            }

            setText('password-success', 'Пароль змінено.');
            setTimeout(close, 600);
        } catch (e) {
            console.error(e);
            setText('password-error', 'Не вдалося підключитися до сервера.');
        } finally {
            saveBtn.disabled = false;
        }
    });
}
document.addEventListener('DOMContentLoaded', async () => {
    setText('profile-error', '');
    setText('profile-success', '');

    // подключаем модалку смены пароля 
    wirePasswordModal();

    const me = await getMe();
    if (!me.isAuthenticated) {
        window.location.href = '/pages/login.html';
        return;
    }

    setText('profile-login', me.login || '—');
    setText('profile-email', me.email || '—');
    // load profile
    try {
        const res = await fetch('/api/profile', { credentials: 'include' });
        if (res.ok) {
            const p = await res.json();
            document.getElementById('email').value = p.email || '';
            document.getElementById('firstName').value = p.firstName || '';
            document.getElementById('lastName').value = p.lastName || '';
            document.getElementById('birthDate').value = toDateInputValue(p.birthDate);
            document.getElementById('address').value = p.address || '';
        } else if (res.status !== 401) {
            const txt = await res.text().catch(() => '');
            setText('profile-error', txt || ('Помилка завантаження профілю. Код: ' + res.status));
        }
    } catch (e) {
        console.error(e);
        setText('profile-error', 'Не вдалося підключитися до сервера.');
    }

    // save
    const form = document.getElementById('profile-form');
    form.addEventListener('submit', async (e) => {
        e.preventDefault();
        setText('profile-error', '');
        setText('profile-success', '');

        const email = document.getElementById('email').value.trim();
        const firstName = document.getElementById('firstName').value.trim();
        const lastName = document.getElementById('lastName').value.trim();
        const birthDateStr = document.getElementById('birthDate').value; // yyyy-mm-dd or ''
        const address = document.getElementById('address').value.trim();

        // отправляем DateTime ISO или null
        const birthDate = birthDateStr ? new Date(birthDateStr + 'T00:00:00').toISOString() : null;

        try {
            const res = await fetch('/api/profile', {
                method: 'PUT',
                headers: { 'Content-Type': 'application/json' },
                credentials: 'include',
                body: JSON.stringify({
                    email: email || null,
                    firstName: firstName || null,
                    lastName: lastName || null,
                    birthDate,
                    address: address || null
                })
            });

            if (res.status === 401) {
                window.location.href = '/pages/login.html';
                return;
            }

            if (!res.ok) {
                const txt = await res.text().catch(() => '');
                setText('profile-error', txt || ('Помилка збереження. Код: ' + res.status));
                return;
            }

            setText('profile-success', 'Збережено.');
        } catch (err) {
            console.error(err);
            setText('profile-error', 'Не вдалося підключитися до сервера.');
        }
    });
});