async function getMe() {
    const res = await fetch('/api/auth/me', { credentials: 'include' });
    return res.ok ? await res.json() : { isAuthenticated: false };
}

async function getCartCount() {
    const res = await fetch('/api/cart', { credentials: 'include' });
    if (res.status === 401) return null;
    if (!res.ok) return null;

    const cart = await res.json();
    if (!cart || !Array.isArray(cart.items)) return 0;

    return cart.items.reduce((sum, x) => sum + (x.quantity || 0), 0);
}

document.addEventListener('DOMContentLoaded', async () => {
    const cartItem = document.getElementById('nav-cart-item');
    const badge = document.getElementById('nav-cart-badge');
    if (!cartItem) return;

    const me = await getMe();
    if (!me.isAuthenticated) {
        cartItem.style.display = 'none';
        return;
    }

    cartItem.style.display = ''; // показать

    // бейдж (опционально)
    const count = await getCartCount();
    if (badge && typeof count === 'number' && count > 0) {
        badge.textContent = String(count);
        badge.style.display = 'inline-block';
    } else if (badge) {
        badge.style.display = 'none';
    }
});

async function updateCartBadge() {
    const badge = document.getElementById('nav-cart-badge');
    if (!badge) return;

    try {
        const res = await fetch('/api/cart', { credentials: 'include' });
        if (res.status === 401) {
            badge.style.display = 'none';
            return;
        }
        if (!res.ok) return;

        const cart = await res.json();
        const count = Array.isArray(cart.items)
            ? cart.items.reduce((sum, x) => sum + (x.quantity || 0), 0)
            : 0;

        badge.textContent = String(count);
        badge.style.display = count > 0 ? 'inline-block' : 'none';
    } catch {
        // молча, чтобы не ломать UI
    }
}

document.addEventListener('DOMContentLoaded', updateCartBadge);