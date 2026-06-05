// cart-drawer.js
(() => {
    function moneyToNumber(price) {
        if (typeof price === 'number') return price;
        const n = parseFloat(String(price).replace(',', '.').replace(/[^\d.]/g, ''));
        return Number.isFinite(n) ? n : 0;
    }

    function formatUah(n) {
        return `${Math.round(n)} ₴`;
    }

    function setDrawerOpen(isOpen) {
        const drawer = document.getElementById('cart-drawer');
        const backdrop = document.getElementById('cart-backdrop');
        if (!drawer || !backdrop) return;

        drawer.classList.toggle('open', isOpen);
        drawer.setAttribute('aria-hidden', isOpen ? 'false' : 'true');
        backdrop.style.display = isOpen ? 'block' : 'none';
        document.body.style.overflow = isOpen ? 'hidden' : '';
    }

    async function fetchCart() {
        const res = await fetch('/api/cart', { credentials: 'include' });
        if (res.status === 401) return { unauthorized: true };
        if (!res.ok) throw new Error(`Помилка завантаження (код ${res.status})`);
        return await res.json();
    }

    async function patchQty(cartItemId, delta) {
        const res = await fetch(`/api/cart/items/${cartItemId}?delta=${delta}`, {
            method: 'PATCH',
            credentials: 'include'
        });
        if (res.status === 401) throw new Error('Unauthorized');
        if (!res.ok) throw new Error('PATCH failed: ' + res.status);
    }

    async function deleteItem(cartItemId) {
        const res = await fetch(`/api/cart/items/${cartItemId}`, {
            method: 'DELETE',
            credentials: 'include'
        });
        if (res.status === 401) throw new Error('Unauthorized');
        if (!res.ok) throw new Error('DELETE failed: ' + res.status);
    }

    async function loadAndRenderCart() {
        const body = document.getElementById('cart-body');
        const totalEl = document.getElementById('cart-total');
        if (!body) return;

        body.innerHTML = 'Завантаження...';
        if (totalEl) totalEl.textContent = '0 ₴';

        let cart;
        try {
            cart = await fetchCart();
        } catch (e) {
            body.innerHTML = `Помилка: ${e?.message || e}`;
            return;
        }

        if (cart.unauthorized) {
            body.innerHTML = 'Увійдіть, щоб бачити кошик.';
            return;
        }

        const items = Array.isArray(cart.items) ? cart.items : [];
        if (items.length === 0) {
            body.innerHTML = 'Кошик порожній.';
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
          <div class="cart-item-mid">
            <p class="cart-item-name">${mi.name || '—'}</p>

            <div class="cart-item-controls" data-id="${x.id}">
              <button class="qty-btn" data-action="dec" type="button" aria-label="Зменшити кількість">-</button>
              <span class="qty-val">${qty}</span>
              <button class="qty-btn" data-action="inc" type="button" aria-label="Збільшити кількість">+</button>

              <button class="qty-remove" data-action="remove" type="button" aria-label="Видалити позицію">×</button>
            </div>

            <div class="cart-item-meta">${formatUah(priceNum)} / шт</div>
          </div>

          <div class="cart-item-sum">${formatUah(priceNum * qty)}</div>
        </div>
      `;
        }).join('');

        if (totalEl) totalEl.textContent = formatUah(total);
    }
    async function refreshCartUi() {
        // 1) перерисовать корзину
        await loadAndRenderCart();

        // 2) обновить бейдж в навбаре, если функция есть (она в nav-cart.js)
        if (typeof updateCartBadge === 'function') {
            try {
                await updateCartBadge();
            } catch (e) {
                console.error('updateCartBadge failed', e);
            }
        }
    }
    function wireUi() {
        const link = document.getElementById('nav-cart-link');
        const closeBtn = document.getElementById('cart-close-btn');
        const backdrop = document.getElementById('cart-backdrop');
        const body = document.getElementById('cart-body');

        link?.addEventListener('click', async (e) => {
            e.preventDefault();
            setDrawerOpen(true);
            await loadAndRenderCart();
            await refreshCartUi();
        });

        closeBtn?.addEventListener('click', () => setDrawerOpen(false));
        backdrop?.addEventListener('click', () => setDrawerOpen(false));
        document.addEventListener('keydown', (e) => { if (e.key === 'Escape') setDrawerOpen(false); });

        // Делегирование кликов по +/−/remove
        body?.addEventListener('click', async (e) => {
            const btn = e.target.closest('button');
            if (!btn) return;

            const wrap = btn.closest('.cart-item-controls');
            const id = wrap?.dataset?.id;
            if (!id) return;

            const action = btn.dataset.action;
            if (!action) return;

            try {
                btn.disabled = true;

                if (action === 'inc') await patchQty(id, +1);
                else if (action === 'dec') await patchQty(id, -1);
                else if (action === 'remove') await deleteItem(id);

                await refreshCartUi(); // <-- ВОТ ЭТО
            } catch (err) {
                console.error(err);
            } finally {
                btn.disabled = false;
            }
        });
    }

    document.addEventListener('DOMContentLoaded', () => {
        console.log('cart-drawer.js loaded');
        wireUi();
    });
})();