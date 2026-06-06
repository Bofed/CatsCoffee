function fmtDate(iso) {
    if (!iso) return '—';
    const d = new Date(iso);
    if (Number.isNaN(d.getTime())) return '—';
    return d.toLocaleString('uk-UA');
}

async function loadOrders() {
    const list = document.getElementById('orders-list');

    try {
        const res = await fetch('/api/employee/orders', {
            credentials: 'include'
        });

        if (res.status === 401) {
            window.location.href = '/pages/login.html';
            return;
        }

        if (res.status === 403) {
            list.innerHTML = `<div class="employee-error">У вас немає доступу до цієї сторінки.</div>`;
            return;
        }

        if (!res.ok) {
            list.innerHTML = `<div class="employee-error">Помилка завантаження замовлень.</div>`;
            return;
        }

        const orders = await res.json();

        if (!orders.length) {
            list.innerHTML = `<div class="employee-empty">Замовлень поки немає.</div>`;
            return;
        }

        list.innerHTML = orders.map(o => `
            <article class="order-card" data-order-id="${o.id}">
                <div class="order-head">
                    <div>
                        <h2>Замовлення #${o.id}</h2>
                        <div class="order-meta">
                            ${o.userLogin} · ${fmtDate(o.createdAtUtc)}
                        </div>
                    </div>

                    <select class="order-status" data-order-id="${o.id}">
                        ${renderStatusOptions(o.status)}
                    </select>
                </div>

                <div class="order-items">
                    ${o.items.map(i => `
                        <div class="order-item">
                            <span>${i.name}</span>
                            <span>x${i.quantity}</span>
                            <span>${i.unitPriceText}</span>
                        </div>
                    `).join('')}
                </div>

                <div class="order-total">
                    Разом: <b>${o.totalPriceText}</b>
                </div>
            </article>
        `).join('');
    } catch (err) {
        console.error(err);
        list.innerHTML = `<div class="employee-error">Не вдалося підключитися до сервера.</div>`;
    }
}

function renderStatusOptions(current) {
    const statuses = ['Created', 'Paid', 'Completed', 'Cancelled'];

    return statuses.map(s => `
        <option value="${s}" ${s === current ? 'selected' : ''}>
            ${statusUk(s)}
        </option>
    `).join('');
}

function statusUk(status) {
    switch (status) {
        case 'Draft': return 'Чернетка';
        case 'Created': return 'Створено';
        case 'Paid': return 'Оплачено';
        case 'Completed': return 'Виконано';
        case 'Cancelled': return 'Скасовано';
        default: return status;
    }
}

async function updateStatus(orderId, status) {
    const res = await fetch(`/api/employee/orders/${orderId}/status`, {
        method: 'PUT',
        headers: { 'Content-Type': 'application/json' },
        credentials: 'include',
        body: JSON.stringify({ status })
    });

    if (!res.ok) {
        const txt = await res.text().catch(() => '');
        alert(txt || 'Не вдалося змінити статус.');
        await loadOrders();
        return;
    }
}
async function clearFinishedOrders() {
    if (!confirm('Видалити всі виконані та скасовані замовлення?'))
        return;

    try {
        const res = await fetch('/api/employee/orders/clear-finished', {
            method: 'DELETE',
            credentials: 'include'
        });

        if (res.status === 401) {
            window.location.href = '/pages/login.html';
            return;
        }

        if (res.status === 403) {
            alert('У вас немає доступу.');
            return;
        }

        if (!res.ok) {
            const txt = await res.text().catch(() => '');
            alert(txt || 'Не вдалося очистити замовлення.');
            return;
        }

        const data = await res.json();
        alert(`Видалено замовлень: ${data.deleted}`);

        await loadOrders();
    } catch (err) {
        console.error(err);
        alert('Не вдалося підключитися до сервера.');
    }
}

document.addEventListener('DOMContentLoaded', async () => {
    await loadOrders();

    const clearBtn = document.getElementById('clear-finished-btn');

    clearBtn?.addEventListener('click', async () => {
        await clearFinishedOrders();
    });

    document.getElementById('orders-list').addEventListener('change', async (e) => {
        const target = e.target;

        if (!target.classList.contains('order-status'))
            return;

        const orderId = target.dataset.orderId;
        const status = target.value;

        await updateStatus(orderId, status);
    });
});