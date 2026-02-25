function setText(id, text) {
    const el = document.getElementById(id);
    if (el) el.textContent = text || '';
}

function clearErrors() {
    setText('login-error', '');
    setText('password-error', '');
    setText('password2-error', '');
    setText('form-error', '');
}

document.addEventListener('DOMContentLoaded', () => {
    const form = document.getElementById('register-form');
    if (!form) return;

    form.addEventListener('submit', async (e) => {
        e.preventDefault();
        clearErrors();

        const login = document.getElementById('login')?.value?.trim() || '';
        const password = document.getElementById('password')?.value || '';
        const password2 = document.getElementById('password2')?.value || '';

        let ok = true;

        if (login.length < 3) {
            setText('login-error', 'Логін має містити щонайменше 3 символи.');
            ok = false;
        }

        if (password.length < 6) {
            setText('password-error', 'Пароль має містити щонайменше 6 символів.');
            ok = false;
        }

        if (password2 !== password) {
            setText('password2-error', 'Паролі не співпадають.');
            ok = false;
        }

        if (!ok) return;

        try {
            const res = await fetch('/api/auth/register', {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify({ login, password })
            });

            if (res.status === 409) {
                setText('form-error', 'Такий логін вже зайнятий. Оберіть інший.');
                return;
            }

            if (!res.ok) {
                const txt = await res.text().catch(() => '');
                setText('form-error', txt || ('Помилка реєстрації. Код: ' + res.status));
                return;
            }

            // регистрация успешна — можно перекинуть на вход
            window.location.href = 'login.html';
        } catch (err) {
            console.error(err);
            setText('form-error', 'Не вдалося підключ  тися до сервера. Спробуйте пізніше.');
        }
    });
});