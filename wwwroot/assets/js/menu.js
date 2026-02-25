let drinksInfo = {}; // будет загружено с API

async function loadMenu() {
    const res = await fetch('/api/menu');
    if (!res.ok) throw new Error('Failed to load menu: ' + res.status);

    const items = await res.json();

    // делаем объект: { espresso: {name,img,ingredients,price}, ... }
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
        </div>
    `;

    const btnClose = inner.querySelector('.modal-close');
    if (btnClose) btnClose.onclick = closeModal;
}

document.addEventListener('DOMContentLoaded', async () => {
    await loadMenu();

    // клики по карточкам (карточки пока у тебя в HTML)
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