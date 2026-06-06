function setUserDrawerOpen(isOpen) {
    const drawer = document.getElementById('user-drawer');
    const backdrop = document.getElementById('user-backdrop');
    if (!drawer || !backdrop) return;

    drawer.classList.toggle('open', isOpen);
    drawer.setAttribute('aria-hidden', isOpen ? 'false' : 'true');
    backdrop.style.display = isOpen ? 'block' : 'none';

    document.body.style.overflow = isOpen ? 'hidden' : '';
}

async function getMe() {
    const res = await fetch('/api/auth/me', { credentials: 'include' });
    if (!res.ok) return { isAuthenticated: false };
    return await res.json();
}

async function doLogout() {
    const res = await fetch('/api/auth/logout', {
        method: 'POST',
        credentials: 'include'
    });

    if (!res.ok) {
        const txt = await res.text().catch(() => '');
        alert(txt || ('Помилка виходу. Код: ' + res.status));
        return;
    }

    // после выхода закрываем панель и уходим на главную/логин
    setUserDrawerOpen(false);
    window.location.href = '/index.html';
}

document.addEventListener('DOMContentLoaded', async () => {
    const userItem = document.getElementById('nav-user-item');
    const loginItem = document.getElementById('nav-login-item');
    const userLink = document.getElementById('nav-user-link');

    const closeBtn = document.getElementById('user-close-btn');
    const backdrop = document.getElementById('user-backdrop');
    const logoutBtn = document.getElementById('user-logout-btn');
    const sub = document.getElementById('user-drawer-sub');
    const employeeOrdersLink = document.getElementById('employee-orders-link');

    const me = await getMe();

    if (me.isAuthenticated) {
        if (userItem) userItem.style.display = '';
        if (loginItem) loginItem.style.display = 'none';
        if (sub) sub.textContent = me.login ? `@${me.login}` : 'Ви увійшли';

        if (employeeOrdersLink) {
            employeeOrdersLink.style.display =
                (me.role === 'Employee' || me.role === 'Admin')
                    ? 'flex'
                    : 'none';
        }
    } else {
        if (userItem) userItem.style.display = 'none';
        if (loginItem) loginItem.style.display = '';

        if (employeeOrdersLink) employeeOrdersLink.style.display = 'none';
    }
    userLink?.addEventListener('click', (e) => {
        e.preventDefault();

        // если не залогинен — на логин
        if (!me.isAuthenticated) {
            window.location.href = '/pages/login.html';
            return;
        }

        setUserDrawerOpen(true);
    });

    closeBtn?.addEventListener('click', () => setUserDrawerOpen(false));
    backdrop?.addEventListener('click', () => setUserDrawerOpen(false));

    document.addEventListener('keydown', (e) => {
        if (e.key === 'Escape') setUserDrawerOpen(false);
    });

    logoutBtn?.addEventListener('click', async () => {
        await doLogout();
    });
});