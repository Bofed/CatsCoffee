function setText(id, text) {
    const el = document.getElementById(id);
    if (el) el.textContent = text || '';
}

function clearMessages() {
    setText('form-error', '');
    setText('form-success', '');
}

function isValidEmail(email) {
    return /^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(email);
}

document.addEventListener('DOMContentLoaded', () => {
    const form = document.getElementById('forgot-password-form');
    const sendBtn = document.getElementById('send-code-btn');
    const resetBtn = document.getElementById('reset-btn');

    const emailInput = document.getElementById('email');
    const codeInput = document.getElementById('code');
    const passwordInput = document.getElementById('new-password');
    const password2Input = document.getElementById('new-password2');

    if (!form || !sendBtn || !resetBtn) return;

    sendBtn.addEventListener('click', async () => {
        clearMessages();

        const email = emailInput.value.trim();

        if (!isValidEmail(email)) {
            setText('form-error', 'Введіть коректну email-адресу.');
            return;
        }

        try {
            sendBtn.disabled = true;
            sendBtn.textContent = 'Надсилання...';

            const res = await fetch('/api/auth/forgot-password', {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify({ email })
            });

            if (!res.ok) {
                const txt = await res.text().catch(() => '');
                setText('form-error', txt || 'Не вдалося надіслати код.');
                return;
            }

            setText('form-success', 'Код надіслано на пошту.');

            codeInput.disabled = false;
            passwordInput.disabled = false;
            password2Input.disabled = false;
            resetBtn.disabled = false;
        } catch (err) {
            console.error(err);
            setText('form-error', 'Помилка підключення до сервера.');
        } finally {
            sendBtn.disabled = false;
            sendBtn.textContent = 'Надіслати код';
        }
    });

    form.addEventListener('submit', async (e) => {
        e.preventDefault();
        clearMessages();

        const email = emailInput.value.trim();
        const code = codeInput.value.trim();
        const newPassword = passwordInput.value;
        const newPassword2 = password2Input.value;

        if (!isValidEmail(email)) {
            setText('form-error', 'Введіть коректну email-адресу.');
            return;
        }

        if (!/^\d{6}$/.test(code)) {
            setText('form-error', 'Код має містити 6 цифр.');
            return;
        }

        if (newPassword.length < 6) {
            setText('form-error', 'Пароль має містити щонайменше 6 символів.');
            return;
        }

        if (newPassword !== newPassword2) {
            setText('form-error', 'Паролі не співпадають.');
            return;
        }

        try {
            resetBtn.disabled = true;
            resetBtn.textContent = 'Зміна паролю...';

            const res = await fetch('/api/auth/reset-password', {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify({ email, code, newPassword })
            });

            if (!res.ok) {
                const txt = await res.text().catch(() => '');
                setText('form-error', txt || 'Не вдалося змінити пароль.');
                return;
            }

            setText('form-success', 'Пароль успішно змінено. Зараз перенаправимо на вхід.');

            setTimeout(() => {
                window.location.href = 'login.html';
            }, 1300);
        } catch (err) {
            console.error(err);
            setText('form-error', 'Помилка підключення до сервера.');
        } finally {
            resetBtn.disabled = false;
            resetBtn.textContent = 'Змінити пароль';
        }
    });
}); 