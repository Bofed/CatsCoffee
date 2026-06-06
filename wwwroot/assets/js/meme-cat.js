let memeCats = [];

document.addEventListener('DOMContentLoaded', async () => {
    const input = document.getElementById('photo-input');
    const btn = document.getElementById('find-btn');
    const previewWrap = document.getElementById('preview-wrap');
    const previewImg = document.getElementById('preview-img');
    const result = document.getElementById('result');

    try {
        const res = await fetch('/api/meme-cats');
        memeCats = await res.json();
    } catch {
        result.textContent = 'Не вдалося завантажити котиків.';
    }

    input.addEventListener('change', () => {
        const file = input.files?.[0];
        if (!file) return;

        previewImg.src = URL.createObjectURL(file);
        previewWrap.style.display = 'block';
        result.innerHTML = '';
    });

    btn.addEventListener('click', async () => {
        const file = input.files?.[0];

        if (!file) {
            result.textContent = 'Спочатку завантажте фото.';
            return;
        }

        const formData = new FormData();
        formData.append('photo', file);

        try {
            btn.disabled = true;
            btn.textContent = 'Пошук котика...';
            result.textContent = '';

            const res = await fetch('/api/meme-cats/match', {
                method: 'POST',
                body: formData
            });

            if (!res.ok) {
                const txt = await res.text().catch(() => '');
                result.textContent = txt || 'Не вдалося знайти котика.';
                return;
            }

            const cat = await res.json();

            result.innerHTML = `
                <h2>Ви схожі на: ${cat.name}</h2>
                <p>Схожість: ${cat.similarity}%</p>
                <img src="${cat.imagePath}" alt="${cat.name}">
                <p>${cat.description}</p>
            `;
        } catch (err) {
            console.error(err);
            result.textContent = 'Помилка підключення до сервера.';
        } finally {
            btn.disabled = false;
            btn.textContent = 'Знайти котика';
        }
    });
});