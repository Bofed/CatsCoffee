function withTimeout(ms, promise) {
    const ctrl = new AbortController();
    const t = setTimeout(() => ctrl.abort(), ms);
    return {
        promise: promise(ctrl.signal).finally(() => clearTimeout(t)),
        controller: ctrl
    };
}

async function getMe(signal) {
    const res = await fetch('/api/auth/me', { credentials: 'include', signal });
    return res.ok ? await res.json() : { isAuthenticated: false };
}

async function logout() {
    const res = await fetch('/api/auth/logout', { method: 'POST', credentials: 'include' });
    return res.ok;
}

document.addEventListener('DOMContentLoaded', async () => {
    const link = document.getElementById('nav-auth-link');
    const logoutBtn = document.getElementById('nav-logout-btn');

    // дефолт: быстро показываем "Вхід", без ожиданий
    if (link) { link.textContent = 'Вхід'; link.href = '/pages/login.html'; }
    if (logoutBtn) logoutBtn.style.display = 'none';

    try {
        const { promise } = withTimeout(600, (signal) => getMe(signal)); // максимум 600мс ждём
        const me = await promise;

        if (me.isAuthenticated) {
            if (link) { link.textContent = 'Профіль'; link.href = '/pages/profile.html'; }

            if (logoutBtn) {
                logoutBtn.style.display = '';
                logoutBtn.onclick = async () => {
                    const ok = await logout();
                    if (ok) window.location.reload();
                };
            }
        }
    } catch {
        // если timeout/abort — просто оставляем "Вхід"
    }
});