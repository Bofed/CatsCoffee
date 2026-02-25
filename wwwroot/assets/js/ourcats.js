// Cats modal logic with data loaded from API (/api/cats)

let catsInfo = {}; // { kit1: {key,name,img,age,color,features,likes,btn}, ... }
let lastCatKey = null;
let lastModalContent = '';

async function loadCats() {
    const res = await fetch('/api/cats', { cache: 'no-store' });
    if (!res.ok) throw new Error('Failed to load cats: ' + res.status);

    const cats = await res.json();

    // ожидаем массив объектов вида:
    // { key, name, img, age, color, features, likes, btn }
    catsInfo = Object.fromEntries(
        (cats || []).map(c => [c.key, c])
    );
}

function closeModal() {
    const modal = document.getElementById('cat-modal');
    if (modal) modal.style.display = 'none';
}

// отрисовка паспорта котика + кнопки доната
function renderPassport(catKey) {
    const info = catsInfo[catKey];
    if (!info) return;

    const inner = document.getElementById('cat-modal-inner');
    if (!inner) return;

    inner.innerHTML = `
    <div class="cat-passport">
      <div class="cat-passport-photo">
        <img src="${info.img}" alt="${info.name}">
      </div>
      <div class="cat-passport-info">
        <h3 class="cat-passport-name">${info.name}</h3>

        <div class="cat-passport-row">
          <span class="label">Вік:</span>
          <span class="value">${info.age || 'невідомо'}</span>
        </div>

        <div class="cat-passport-row">
          <span class="label">Колір шерсті:</span>
          <span class="value">${info.color || '—'}</span>
        </div>

        <div class="cat-passport-row">
          <span class="label">Особливості:</span>
          <span class="value">${info.features || '—'}</span>
        </div>

        <div class="cat-passport-row">
          <span class="label">Що полюбляє:</span>
          <span class="value">${info.likes || '—'}</span>
        </div>
      </div>
    </div>

    <button class="cat-modal-btn cat-modal-btn-main" type="button">
      ${info.btn || 'Підтримати котика >'}
    </button>
  `;
}

function showModal() {
    const modal = document.getElementById('cat-modal');
    if (modal) modal.style.display = 'flex';
}

function bindCardClicks() {
    // карточки котиков у вас пока статические в HTML
    document.querySelectorAll('.cat-card').forEach(card => {
        card.addEventListener('click', () => {
            const catKey = card.dataset.cat;
            if (!catKey || !catsInfo[catKey]) return;

            lastCatKey = catKey;
            renderPassport(catKey);
            showModal();
        });
    });
}

function bindCloseActions() {
    // крестик
    const closeBtn = document.querySelector('.cat-modal-close');
    if (closeBtn) closeBtn.addEventListener('click', closeModal);

    // клик по фону
    const modal = document.getElementById('cat-modal');
    if (modal) {
        modal.addEventListener('click', (e) => {
            if (e.target === modal) closeModal();
        });
    }
}

function bindModalInnerActions() {
    const modalInner = document.getElementById('cat-modal-inner');
    if (!modalInner) return;

    // event delegation
    modalInner.addEventListener('click', (e) => {
        const target = e.target;

        // 1) Открыть блок доната
        if (target && target.classList && target.classList.contains('cat-modal-btn-main')) {
            const info = catsInfo[lastCatKey];
            if (!info) return;

            // запомним паспорт
            lastModalContent = modalInner.innerHTML;

            modalInner.innerHTML = `
        <div class="donate-block">
          <h3>Підтримати цього котика</h3>

          <p class="donate-text">
            Ви можете переказати будь-яку суму за реквізитами:
          </p>

          <div class="donate-card-wrapper">
            <span class="donate-card-label">IBAN</span>
            <div class="donate-card" id="donate-iban">
              UA583220010000026200312743140
            </div>
            <button class="donate-copy-btn" type="button">
              Скопіювати
            </button>
          </div>

          <p class="donate-text">
            Або відскануйте QR‑код:
          </p>

          <div class="donate-qr-wrapper">
            <img src="/assets/img/monobank.jpg"
                 alt="QR Monobank"
                 class="donate-qr">
          </div>

          <p class="donate-text donate-thanks">
            Дякуємо за вашу доброту!
          </p>

          <button class="cat-modal-back" type="button">
            Назад до паспорта
          </button>
        </div>
      `;
            return;
        }

        // 2) Кнопка "Скопіювати"
        if (target && target.classList && target.classList.contains('donate-copy-btn')) {
            const ibanEl = document.getElementById('donate-iban');
            if (!ibanEl) return;

            const iban = (ibanEl.textContent || '').trim();

            navigator.clipboard?.writeText(iban).then(() => {
                target.textContent = 'Скопійовано';
                setTimeout(() => { target.textContent = 'Скопіювати'; }, 1500);
            }).catch(() => {
                target.textContent = 'Помилка';
                setTimeout(() => { target.textContent = 'Скопіювати'; }, 1500);
            });

            return;
        }

        // 3) Кнопка "Назад до паспорта"
        if (target && target.classList && target.classList.contains('cat-modal-back')) {
            if (lastModalContent) modalInner.innerHTML = lastModalContent;
            return;
        }
    });
}

function showLoadError(err) {
    console.error(err);
    // по желанию: можно вывести текст ошибки в модалке/на странице
}

document.addEventListener('DOMContentLoaded', async () => {
    try {
        await loadCats();
    } catch (err) {
        showLoadError(err);
        // даже если API не отдал котов, не падаем
        catsInfo = {};
    }

    bindCardClicks();
    bindCloseActions();
    bindModalInnerActions();
});