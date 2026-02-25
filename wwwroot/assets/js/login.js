function setText(id, text) {
    const el = document.getElementById(id);
    if (el) el.textContent = text || '';
}

document.addEventListener('DOMContentLoaded', () => {
    const form = document.getElementById('login-form');
    if (!form) return;

    form.addEventListener('submit', async (e) => {
        e.preventDefault();

        setText('form-error', '');

        const login = document.getElementById('login')?.value?.trim() || '';
        const password = document.getElementById('password')?.value || '';

        if (!login) return setText('form-error', 'Будь ласка, введіть логін.');
        if (!password) return setText('form-error', 'Будь ласка, введіть пароль.');

        try {
            const res = await fetch('/api/auth/login', {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                // если cookie auth — оставь include (на одном origin не мешает)
                credentials: 'include',
                body: JSON.stringify({ login, password })
            });

            if (res.status === 401) {
                setText('form-error', 'Невірний логін або пароль.');
                return;
            }

            if (!res.ok) {
                const txt = await res.text().catch(() => '');
                setText('form-error', txt || ('Помилка входу. Код: ' + res.status));
                return;
            }

            const data = await res.json().catch(() => null);

            // Редирект по роли (можно поменять под твои страницы)
            if (data?.role === 'Employee') window.location.href = 'employee.html';
            else if (data?.role === 'Admin') window.location.href = 'admin.html';
            else window.location.href = '../index.html';
        } catch (err) {
            console.error(err);
            setText('form-error', 'Не вдалося підключитися до сервера. Спробуйте пізніше.');
        }
    });
});