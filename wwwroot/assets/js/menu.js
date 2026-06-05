let drinksInfo = {}; 

//Приклад фетчу меню з сервера
async function loadMenu() {
    const res = await fetch('/api/menu');
    if (!res.ok) throw new Error('Failed to load menu: ' + res.status);

    const items = await res.json();

    drinksInfo = Object.fromEntries(items.map(x => [
        x.key,
        { name: x.name, img: x.imageUrl, ingredients: x.ingredients, price: x.price }
    ]));
}

function closeModal() {
    const modal = document.getElementById('drink-modal');
    if (modal) modal.style.display = 'none';
}

function renderDrinkPassport(key) {
    const d = drinksInfo[key];
    if (!d) return;

    const inner = document.getElementById('drink-modal-inner');
    if (!inner) return;

    inner.innerHTML = `
        <span class="modal-close">&times;</span>
        <div class="drink-passport">
            <img src="${d.img}" alt="${d.name}">
            <h3>${d.name}</h3>
            <p class="ingridients"><b>Інгредієнти:</b> ${d.ingredients}</p>
            <p class="price">${d.price}</p>

            <button class="add-to-cart-btn" type="button" data-key="${key}">
                Додати в кошик
            </button>

            <div class="modal-msg" id="cart-msg" style="display:none;"></div>
        </div>
    `;

    inner.querySelector('.modal-close')?.addEventListener('click', closeModal);

    inner.querySelector('.add-to-cart-btn')?.addEventListener('click', async (e) => {
        const k = e.currentTarget.dataset.key;
        await addToCart(k, 1);
    });
}

function showCartMsg(text, isError = false) {
    const el = document.getElementById('cart-msg');
    if (!el) return;
    el.textContent = text;
    el.style.display = text ? 'block' : 'none';
    el.style.color = isError ? '#b00020' : '#1b5e20';
}

async function refreshCartBadgeSafe() {
    if (typeof updateCartBadge === 'function') {
        try {
            await updateCartBadge();
        } catch (e) {
            console.error('updateCartBadge failed', e);
        }
    }
}

async function addToCart(menuItemKey, quantity) {
    showCartMsg('');

    try {
        const res = await fetch('/api/cart/items', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            credentials: 'include', //  cookie
            body: JSON.stringify({ menuItemKey, quantity })
        });

        if (res.status === 401) {
            window.location.href = '/pages/login.html';
            return;
        }

        if (!res.ok) {
            const txt = await res.text().catch(() => '');
            showCartMsg(txt || ('Помилка. Код: ' + res.status), true);
            return;
        }

        showCartMsg('Додано у кошик.');

        // ✅ ОБНОВИТЬ БЕЙДЖ
        await refreshCartBadgeSafe();

    } catch (e) {
        console.error(e);
        showCartMsg('Не вдалося підключитися до сервера.', true);
    }
}

document.addEventListener('DOMContentLoaded', async () => {
    await loadMenu();

    // клики по карточкам 
    document.querySelectorAll('.menu-card').forEach(card => {
        card.addEventListener('click', () => {
            const key = card.dataset.drink;
            if (!key || !drinksInfo[key]) return;

            renderDrinkPassport(key);

            const modal = document.getElementById('drink-modal');
            if (modal) modal.style.display = 'flex';
        });
    });

    // закрытие по клику на фон
    const modal = document.getElementById('drink-modal');
    if (modal) {
        modal.addEventListener('click', (e) => {
            if (e.target.id === 'drink-modal') closeModal();
        });
    }
});