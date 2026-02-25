function moneyToNumber(price) {
    // Если price уже number — ок
    if (typeof price === 'number') return price;

    // Если строка типа "40 ₴" или "40" или "40.00"
    const n = parseFloat(String(price).replace(',', '.').replace(/[^\d.]/g, ''));
    return Number.isFinite(n) ? n : 0;
}

function formatUah(n) {
    // простая форматировка
    return `${Math.round(n)} ₴`;
}

function setDrawerOpen(isOpen) {
    const drawer = document.getElementById('cart-drawer');
    const backdrop = document.getElementById('cart-backdrop');
    if (!drawer || !backdrop) return;

    drawer.classList.toggle('open', isOpen);
    drawer.setAttribute('aria-hidden', isOpen ? 'false' : 'true');
    backdrop.style.display = isOpen ? 'block' : 'none';

    // запретить прокрутку страницы когда открыто
    document.body.style.overflow = isOpen ? 'hidden' : '';
}

async function loadAndRenderCart() {
    const body = document.getElementById('cart-body');
    const totalEl = document.getElementById('cart-total');
    if (!body) return;

    body.innerHTML = 'Завантаження...';

    const res = await fetch('/api/cart', { credentials: 'include' });
    if (res.status === 401) {
        body.innerHTML = 'Увійдіть, щоб бачити кошик.';
        if (totalEl) totalEl.textContent = '0 ₴';
        return;
    }
    if (!res.ok) {
        body.innerHTML = `Помилка завантаження (код ${res.status})`;
        if (totalEl) totalEl.textContent = '0 ₴';
        return;
    }

    const cart = await res.json();
    const items = Array.isArray(cart.items) ? cart.items : [];

    if (items.length === 0) {
        body.innerHTML = 'Кошик порожній.';
        if (totalEl) totalEl.textContent = '0 ₴';
        return;
    }

    let total = 0;

    body.innerHTML = items.map(x => {
        const mi = x.menuItem || {};
        const qty = x.quantity || 0;
        const priceNum = moneyToNumber(mi.price);
        total += priceNum * qty;

        return `
      <div class="cart-item">
        <img src="${mi.imageUrl || ''}" alt="${mi.name || ''}">
        <div>
          <p class="cart-item-name">${mi.name || '—'}</p>
          <div class="cart-item-meta">${formatUah(priceNum)} × ${qty}</div>
        </div>
        <div class="cart-item-qty">${formatUah(priceNum * qty)}</div>
      </div>
    `;
    }).join('');

    if (totalEl) totalEl.textContent = formatUah(total);
}

document.addEventListener('DOMContentLoaded', () => {
    const link = document.getElementById('nav-cart-link');
    const closeBtn = document.getElementById('cart-close-btn');
    const backdrop = document.getElementById('cart-backdrop');

    if (link) {
        link.addEventListener('click', async (e) => {
            e.preventDefault();
            setDrawerOpen(true);
            await loadAndRenderCart();
        });
    }

    closeBtn?.addEventListener('click', () => setDrawerOpen(false));
    backdrop?.addEventListener('click', () => setDrawerOpen(false));

    document.addEventListener('keydown', (e) => {
        if (e.key === 'Escape') setDrawerOpen(false);
    });
});