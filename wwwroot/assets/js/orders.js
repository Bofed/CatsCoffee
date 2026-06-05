function esc(s) {
    return String(s ?? '')
        .replaceAll('&', '&amp;')
        .replaceAll('<', '&lt;')
        .replaceAll('>', '&gt;')
        .replaceAll('"', '&quot;')
        .replaceAll("'", '&#039;');
}

function badgeClass(status) {
    const s = (status || '').toLowerCase();
    if (s === 'created') return 'badge badge-created';
    if (s === 'paid') return 'badge badge-paid';
    if (s === 'completed') return 'badge badge-completed';
    if (s === 'cancelled') return 'badge badge-cancelled';
    if (s === 'draft') return 'badge badge-draft';
    return 'badge';
}

function formatDateUtc(iso) {
    if (!iso) return '—';
    const d = new Date(iso);
    if (Number.isNaN(d.getTime())) return '—';
    return d.toLocaleString('uk-UA');
}

async function loadOrders() {
    const list = document.getElementById('orders-list');
    if (!list) return;

    list.innerHTML = `<div class="orders-empty">Завантаження...</div>`;

    const res = await fetch('/api/my/orders', { credentials: 'include' });
    if (res.status === 401) {
        window.location.href = '/pages/login.html';
        return;
    }
    if (!res.ok) {
        const txt = await res.text().catch(() => '');
        list.innerHTML = `<div class="orders-empty">Помилка завантаження (код ${res.status}). ${esc(txt)}</div>`;
        return;
    }

    const data = await res.json();
    const orders = Array.isArray(data.orders) ? data.orders : [];

    if (orders.length === 0) {
        list.innerHTML = `<div class="orders-empty">У вас ще немає замовлень.</div>`;
        return;
    }

    list.innerHTML = orders.map(o => {
        const items = Array.isArray(o.items) ? o.items : [];
        const itemsHtml = items.map(i => `
      <div class="order-item">
        <div>
          <div class="order-item-name">${esc(i.name)}</div>
          <div class="order-item-meta">${esc(i.unitPriceText)} × ${esc(i.quantity)}</div>
        </div>
        <div style="font-weight:1000; white-space:nowrap;">×${esc(i.quantity)}</div>
      </div>
    `).join('');

        return `
      <article class="order-card">
        <div class="order-top">
          <div>
            <div class="order-id">Замовлення №${esc(o.id)}</div>
            <div class="order-meta">${formatDateUtc(o.createdAtUtc)}</div>
          </div>
          <div class="order-badges">
            <span class="${badgeClass(o.status)}">${esc(o.status)}</span>
          </div>
        </div>

        <div class="order-items">
          ${itemsHtml || `<div class="orders-empty">Немає позицій</div>`}
        </div>

        <div class="order-total">
          <span>Разом</span>
          <b>${esc(o.totalPriceText || '—')}</b>
        </div>
      </article>
    `;
    }).join('');
}
async function clearCompletedOrders() {
    const msg = document.getElementById('orders-clear-msg');
    const btn = document.getElementById('orders-clear-btn');

    const setMsg = (t, isError = false) => {
        if (!msg) return;
        msg.textContent = t || '';
        msg.style.display = t ? 'block' : 'none';
        msg.style.color = isError ? '#b00020' : '#1b5e20';
    };

    if (!confirm('Видалити всі виконані/скасовані замовлення?')) return;

    try {
        btn && (btn.disabled = true);
        setMsg('Очищення...');

        const res = await fetch('/api/my/orders/completed', {
            method: 'DELETE',
            credentials: 'include'
        });

        if (res.status === 401) {
            window.location.href = '/pages/login.html';
            return;
        }

        if (!res.ok) {
            const txt = await res.text().catch(() => '');
            setMsg(txt || ('Помилка. Код: ' + res.status), true);
            return;
        }

        const data = await res.json().catch(() => ({}));
        setMsg(`Видалено: ${data.deleted ?? 0}`);
        await loadOrders(); // перезагрузить список
    } catch (e) {
        console.error(e);
        setMsg('Не вдалося підключитися до сервера.', true);
    } finally {
        btn && (btn.disabled = false);
    }
}

document.addEventListener('DOMContentLoaded', () => {
    document.getElementById('orders-clear-btn')
        ?.addEventListener('click', clearCompletedOrders);
});

document.addEventListener('DOMContentLoaded', loadOrders);