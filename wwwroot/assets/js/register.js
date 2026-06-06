function setText(id, text) {
    const el = document.getElementById(id);
    if (el) el.textContent = text || '';
}

function clearErrors() {
    setText('login-error', '');
    setText('email-error', '');
    setText('password-error', '');
    setText('password2-error', '');
    setText('form-error', '');
}

function isValidEmail(email) {
    return /^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(email);
}

document.addEventListener('DOMContentLoaded', () => {
    const form = document.getElementById('register-form');
    if (!form) return;

    form.addEventListener('submit', async (e) => {
        e.preventDefault();
        clearErrors();

        const login = document.getElementById('login')?.value?.trim() || '';
        const email = document.getElementById('email')?.value?.trim() || '';
        const password = document.getElementById('password')?.value || '';
        const password2 = document.getElementById('password2')?.value || '';

        let ok = true;

        if (login.length < 3) {
            setText('login-error', 'Логін має містити щонайменше 3 символи.');
            ok = false;
        }

        if (!isValidEmail(email)) {
            setText('email-error', 'Введіть коректну email-адресу.');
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
                body: JSON.stringify({ login, email, password })
            });

            if (res.status === 409) {
                const txt = await res.text().catch(() => '');

                if (txt.toLowerCase().includes('email')) {
                    setText('email-error', 'Така пошта вже використовується.');
                } else {
                    setText('login-error', 'Такий логін вже зайнятий.');
                }

                return;
            }

            if (!res.ok) {
                const txt = await res.text().catch(() => '');
                setText('form-error', txt || ('Помилка реєстрації. Код: ' + res.status));
                return;
            }

            window.location.href = 'login.html';
        } catch (err) {
            console.error(err);
            setText('form-error', 'Не вдалося підключитися до сервера. Спробуйте пізніше.');
        }
    });
});