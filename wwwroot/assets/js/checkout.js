function moneyToNumber(price) {
    if (typeof price === 'number') return price;
    const n = parseFloat(String(price).replace(',', '.').replace(/[^\d.]/g, ''));
    return Number.isFinite(n) ? n : 0;
}

function formatUah(n) {
    return `${Math.round(n)} ₴`;
}

function showMsg(id, text) {
    const el = document.getElementById(id);
    if (!el) return;
    el.textContent = text || '';
    el.style.display = text ? 'block' : 'none';
}

async function loadCartIntoSummary() {
    const list = document.getElementById('summary-list');
    const totalEl = document.getElementById('summary-total');
    if (!list || !totalEl) return;

    list.innerHTML = `<div class="summary-empty">Завантаження...</div>`;
    totalEl.textContent = `0 ₴`;

    const res = await fetch('/api/cart', { credentials: 'include' });
    if (res.status === 401) {
        // не залогинен — отправим на login
        window.location.href = '/pages/login.html';
        return;
    }
    if (!res.ok) {
        list.innerHTML = `<div class="summary-empty">Помилка завантаження кошика (код ${res.status}).</div>`;
        return;
    }

    const cart = await res.json();
    const items = Array.isArray(cart.items) ? cart.items : [];

    if (items.length === 0) {
        list.innerHTML = `<div class="summary-empty">Кошик порожній. Додайте щось у меню 🙂</div>`;
        return;
    }

    let total = 0;

    list.innerHTML = items.map(x => {
        const mi = x.menuItem || {};
        const qty = x.quantity || 0;
        const unit = moneyToNumber(mi.price);
        const line = unit * qty;
        total += line;

        return `
      <div class="cart-item" style="margin:0; box-shadow:none;">
        <img src="${mi.imageUrl || ''}" alt="${mi.name || ''}">
        <div>
          <p class="cart-item-name">${mi.name || '—'}</p>
          <div class="cart-item-meta">${formatUah(unit)} × ${qty}</div>
        </div>
        <div class="cart-item-qty">${formatUah(line)}</div>
      </div>
    `;
    }).join('');

    totalEl.textContent = formatUah(total);
}

async function submitOrder(payload) {
    showMsg('checkout-error', '');
    showMsg('checkout-success', '');

    const res = await fetch('/api/orders', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        credentials: 'include',
        body: JSON.stringify(payload)
    });

    if (res.status === 401) {
        window.location.href = '/pages/login.html';
        return;
    }

    if (!res.ok) {
        const txt = await res.text().catch(() => '');
        showMsg('checkout-error', txt || `Помилка оформлення (код ${res.status}).`);
        return;
    }

    const data = await res.json().catch(() => null);
    showMsg('checkout-success', 'Замовлення створено! Дякуємо ❤️');

    if (data?.orderId) {
        setTimeout(() => {
            const url =
                `/pages/order-success.html?orderId=${encodeURIComponent(data.orderId)}` +
                `&total=${encodeURIComponent(data.totalPriceText || '')}`;
            window.location.href = url;
        }, 600);
    }
}

document.addEventListener('DOMContentLoaded', async () => {
    await loadCartIntoSummary();
    await autofillFromProfile();

    const form = document.getElementById('checkout-form');
    if (!form) return;

    form.addEventListener('submit', async (e) => {
        e.preventDefault();

        const fullName = document.getElementById('fullName')?.value?.trim() || '';
        const phone = document.getElementById('phone')?.value?.trim() || '';
        const email = document.getElementById('email')?.value?.trim() || '';
        const address = document.getElementById('address')?.value?.trim() || '';
        const comment = document.getElementById('comment')?.value?.trim() || '';

        const deliveryType = (new FormData(form).get('deliveryType') || 'pickup').toString();

        // простая валидация
        if (fullName.length < 2) return showMsg('checkout-error', 'Вкажіть імʼя та прізвище.');
        if (phone.length < 7) return showMsg('checkout-error', 'Вкажіть номер телефону.');

        if (deliveryType === 'delivery' && address.length < 5)
            return showMsg('checkout-error', 'Для доставки вкажіть адресу.');

        await submitOrder({ fullName, phone, email, deliveryType, address, comment });
    });
});

async function autofillFromProfile() {
    const fullNameEl = document.getElementById('fullName');
    const phoneEl = document.getElementById('phone');
    const emailEl = document.getElementById('email');
    const addressEl = document.getElementById('address');

    // если форма на странице отсутствует — выходим
    if (!fullNameEl || !phoneEl || !emailEl || !addressEl) return;

    // если пользователь уже что-то ввел — не трогаем
    const hasUserInput =
        (fullNameEl.value && fullNameEl.value.trim().length > 0) ||
        (phoneEl.value && phoneEl.value.trim().length > 0) ||
        (emailEl.value && emailEl.value.trim().length > 0) ||
        (addressEl.value && addressEl.value.trim().length > 0);

    // можно: даже если что-то заполнено, всё равно заполнять только пустые поля (я так и сделаю)
    try {
        const res = await fetch('/api/profile', { credentials: 'include' });

        if (res.status === 401) return; // не залогинен
        if (!res.ok) return;

        const p = await res.json();

        // ожидаем что p примерно: { firstName, lastName, birthDate, address }
        const firstName = (p.firstName || '').trim();
        const lastName = (p.lastName || '').trim();
        const address = (p.address || '').trim();

        const combinedName = `${firstName} ${lastName}`.trim();

        // ВАЖНО: твой ProfileDto сейчас не содержит phone/email.
        // Поэтому phone/email заполнить можно только если ты добавишь их в профиль.
        if (!fullNameEl.value.trim() && combinedName) fullNameEl.value = combinedName;
        if (!addressEl.value.trim() && address) addressEl.value = address;

        // phone/email пока неоткуда брать — оставим как есть
    } catch {
        // тихо
    }
}