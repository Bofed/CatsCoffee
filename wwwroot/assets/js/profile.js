function setText(id, text) {
    const el = document.getElementById(id);
    if (!el) return;

    const val = (text || '').trim();
    el.textContent = val;
    el.style.display = val ? 'block' : 'none';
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

document.addEventListener('DOMContentLoaded', async () => {
    setText('profile-error', '');
    setText('profile-success', '');

    const me = await getMe();
    if (!me.isAuthenticated) {
        window.location.href = '/pages/login.html';
        return;
    }

    setText('profile-login', me.login || '—');
    setText('profile-role', me.role || '—');

    // load profile
    try {
        const res = await fetch('/api/profile', { credentials: 'include' });
        if (res.ok) {
            const p = await res.json();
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

    // logout
    const logoutBtn = document.getElementById('logout-btn');
    logoutBtn.addEventListener('click', async () => {
        setText('profile-error', '');
        setText('profile-success', '');

        try {
            const res = await fetch('/api/auth/logout', { method: 'POST', credentials: 'include' });
            if (!res.ok) {
                setText('profile-error', 'Помилка виходу. Код: ' + res.status);
                return;
            }
            window.location.href = '/index.html';
        } catch (e) {
            console.error(e);
            setText('profile-error', 'Не вдалося підключитися до сервера.');
        }
    });
});