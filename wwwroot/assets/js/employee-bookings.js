function fmtDate(iso) {
    if (!iso) return '—';
    const d = new Date(iso);
    if (Number.isNaN(d.getTime())) return '—';
    return d.toLocaleString('uk-UA');
}

async function loadBookings() {
    const list = document.getElementById('bookings-list');

    try {
        const res = await fetch('/api/employee/bookings', {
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
            list.innerHTML = `<div class="employee-error">Помилка завантаження бронювань.</div>`;
            return;
        }

        const bookings = await res.json();

        if (!bookings.length) {
            list.innerHTML = `<div class="employee-empty">Бронювань поки немає.</div>`;
            return;
        }

        list.innerHTML = bookings.map(b => `
            <article class="order-card" data-booking-id="${b.id}">
                <div class="order-head">
                    <div>
                        <h2>Бронювання #${b.id}</h2>
                        <div class="order-meta">
                            ${b.userLogin} · ${fmtDate(b.startAtUtc)}
                        </div>
                    </div>

                    <select class="booking-status" data-booking-id="${b.id}">
                        ${renderStatusOptions(b.status)}
                    </select>
                </div>

                <div class="order-items">
                    <div class="order-item">
                        <span>Локація</span>
                        <span></span>
                        <span>${b.locationName || '—'}</span>
                    </div>

                    <div class="order-item">
                        <span>Гостей</span>
                        <span></span>
                        <span>${b.guestsCount}</span>
                    </div>

                    <div class="order-item">
                        <span>Тривалість</span>
                        <span></span>
                        <span>${b.durationMinutes} хв.</span>
                    </div>

                    <div class="order-item">
                        <span>Нотатки</span>
                        <span></span>
                        <span>${b.notes || '—'}</span>
                    </div>
                </div>
            </article>
        `).join('');
    } catch (err) {
        console.error(err);
        list.innerHTML = `<div class="employee-error">Не вдалося підключитися до сервера.</div>`;
    }
}

function renderStatusOptions(current) {
    const statuses = ['Created', 'Confirmed', 'Completed', 'Cancelled'];

    return statuses.map(s => `
        <option value="${s}" ${s === current ? 'selected' : ''}>
            ${statusUk(s)}
        </option>
    `).join('');
}

function statusUk(status) {
    switch (status) {
        case 'Created': return 'Створено';
        case 'Confirmed': return 'Підтверджено';
        case 'Completed': return 'Виконано';
        case 'Cancelled': return 'Скасовано';
        default: return status;
    }
}

async function updateStatus(bookingId, status) {
    const res = await fetch(`/api/employee/bookings/${bookingId}/status`, {
        method: 'PUT',
        headers: { 'Content-Type': 'application/json' },
        credentials: 'include',
        body: JSON.stringify({ status })
    });

    if (!res.ok) {
        const txt = await res.text().catch(() => '');
        alert(txt || 'Не вдалося змінити статус.');
        await loadBookings();
        return;
    }
}

async function clearFinishedBookings() {
    if (!confirm('Видалити всі виконані та скасовані бронювання?'))
        return;

    try {
        const res = await fetch('/api/employee/bookings/clear-finished', {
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
            alert(txt || 'Не вдалося очистити бронювання.');
            return;
        }

        const data = await res.json();
        alert(`Видалено бронювань: ${data.deleted}`);

        await loadBookings();
    } catch (err) {
        console.error(err);
        alert('Не вдалося підключитися до сервера.');
    }
}

document.addEventListener('DOMContentLoaded', async () => {
    await loadBookings();

    const clearBtn = document.getElementById('clear-finished-btn');

    clearBtn?.addEventListener('click', async () => {
        await clearFinishedBookings();
    });

    document.getElementById('bookings-list').addEventListener('change', async (e) => {
        const target = e.target;

        if (!target.classList.contains('booking-status'))
            return;

        const bookingId = target.dataset.bookingId;
        const status = target.value;

        await updateStatus(bookingId, status);
    });
});