function esc(s) {
    return String(s ?? '')
        .replaceAll('&', '&amp;')
        .replaceAll('<', '&lt;')
        .replaceAll('>', '&gt;')
        .replaceAll('"', '&quot;')
        .replaceAll("'", '&#039;');
}

function setMsg(text, isError = false) {
    const el = document.getElementById('booking-msg');
    if (!el) return;
    el.textContent = text || '';
    el.style.display = text ? 'block' : 'none';
    el.style.color = isError ? '#b00020' : '#1b5e20';
}

function toUtcIsoFromLocalInput(value) {
    // value: "2026-06-05T18:30"
    const d = new Date(value);
    return d.toISOString();
}

async function loadLocations() {
    const sel = document.getElementById('booking-location');
    if (!sel) return;

    const res = await fetch('/api/cafe-locations/active');
    if (!res.ok) {
        sel.innerHTML = `<option value="">Немає локацій</option>`;
        return;
    }
    const loc = await res.json();
    sel.innerHTML = `<option value="${loc.id}">${esc(loc.name)} (${esc(loc.address)})</option>`;
}

async function loadBookings() {
    const list = document.getElementById('bookings-list');
    if (!list) return;

    list.innerHTML = `<div class="bookings-empty">Завантаження...</div>`;

    const res = await fetch('/api/my/bookings', { credentials: 'include' });
    if (res.status === 401) {
        window.location.href = '/pages/login.html';
        return;
    }
    if (!res.ok) {
        const txt = await res.text().catch(() => '');
        list.innerHTML = `<div class="bookings-empty">Помилка (код ${res.status}). ${esc(txt)}</div>`;
        return;
    }

    const data = await res.json();
    const bookings = Array.isArray(data.bookings) ? data.bookings : [];

    if (bookings.length === 0) {
        list.innerHTML = `<div class="bookings-empty">У вас ще немає бронювань.</div>`;
        return;
    }

    list.innerHTML = bookings.map(b => `
    <article class="booking-card">
      <div class="booking-top">
        <div>
          <div class="booking-id">Бронювання №${esc(b.id)}</div>
          <div class="booking-meta">${esc(b.cafe?.name)} · ${esc(b.cafe?.address)}</div>
        </div>
        <div class="booking-status">${esc(b.status)}</div>
      </div>

      <div class="booking-row"><b>Початок:</b> ${esc(new Date(b.startAtUtc).toLocaleString('uk-UA'))}</div>
      <div class="booking-row"><b>Тривалість:</b> ${esc(b.durationMinutes)} хв</div>
      <div class="booking-row"><b>Гостей:</b> ${esc(b.guestsCount)}</div>
      ${b.notes ? `<div class="booking-row"><b>Нотатки:</b> ${esc(b.notes)}</div>` : ''}

      ${(String(b.status).toLowerCase() === 'created' || String(b.status).toLowerCase() === 'confirmed')
            ? `<button class="booking-cancel" data-id="${esc(b.id)}" type="button">Скасувати</button>`
            : ''}
    </article>
  `).join('');

    list.querySelectorAll('.booking-cancel').forEach(btn => {
        btn.addEventListener('click', async () => {
            const id = btn.dataset.id;
            if (!id) return;
            if (!confirm('Скасувати бронювання?')) return;

            const r = await fetch(`/api/my/bookings/${id}/cancel`, {
                method: 'POST',
                credentials: 'include'
            });

            if (!r.ok) {
                alert('Помилка: ' + r.status);
                return;
            }
            await loadBookings();
        });
    });
}

async function createBooking(e) {
    e.preventDefault();
    setMsg('');

    const locId = Number(document.getElementById('booking-location')?.value || 0);
    const startLocal = document.getElementById('booking-start')?.value;
    const duration = Number(document.getElementById('booking-duration')?.value || 0);
    const guests = Number(document.getElementById('booking-guests')?.value || 0);
    const notes = document.getElementById('booking-notes')?.value || null;

    if (!locId || !startLocal) {
        setMsg('Заповніть локацію та дату.', true);
        return;
    }

    const payload = {
        cafeLocationId: locId,
        startAtUtc: toUtcIsoFromLocalInput(startLocal),
        durationMinutes: duration,
        guestsCount: guests,
        notes
    };

    const res = await fetch('/api/my/bookings', {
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
        setMsg(txt || ('Помилка. Код: ' + res.status), true);
        return;
    }

    setMsg('Бронювання створено.');
    await loadBookings();
}

function pad2(n) { return String(n).padStart(2, '0'); }

function toLocalDatetimeMinValue(d) {
    return `${d.getFullYear()}-${pad2(d.getMonth() + 1)}-${pad2(d.getDate())}T${pad2(d.getHours())}:${pad2(d.getMinutes())}`;
}

function setStartMinNow() {
    const el = document.getElementById('booking-start');
    if (!el) return;

    const now = new Date();

    el.min = toLocalDatetimeMinValue(now);

    if (el.value && el.value < el.min) el.value = el.min;
}

function setClearMsg(text, isError = false) {
    const el = document.getElementById('bookings-clear-msg');
    if (!el) return;
    el.textContent = text || '';
    el.style.display = text ? 'block' : 'none';
    el.style.color = isError ? '#b00020' : '#1b5e20';
}

async function clearFinishedBookings() {
    const btn = document.getElementById('bookings-clear-btn');
    if (!btn) return;

    if (!confirm('Видалити всі завершені/скасовані бронювання?')) return;

    try {
        btn.disabled = true;
        setClearMsg('Очищення...');

        const res = await fetch('/api/my/bookings/finished', {
            method: 'DELETE',
            credentials: 'include'
        });

        if (res.status === 401) {
            window.location.href = '/pages/login.html';
            return;
        }

        if (!res.ok) {
            const txt = await res.text().catch(() => '');
            setClearMsg(txt || ('Помилка. Код: ' + res.status), true);
            return;
        }

        const data = await res.json().catch(() => ({}));
        setClearMsg(`Видалено: ${data.deleted ?? 0}`);
        await loadBookings();
    } catch (e) {
        console.error(e);
        setClearMsg('Не вдалося підключитися до сервера.', true);
    } finally {
        btn.disabled = false;
    }
}

document.addEventListener('DOMContentLoaded', async () => {
    setStartMinNow();
    await loadLocations();
    await loadBookings();
    document.getElementById('booking-form')?.addEventListener('submit', createBooking);

    // ✅ вот это добавь
    document.getElementById('bookings-clear-btn')?.addEventListener('click', clearFinishedBookings);
});