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

    btn.addEventListener('click', () => {
        if (!input.files?.[0]) {
            result.textContent = 'Спочатку завантажте фото.';
            return;
        }

        if (!memeCats.length) {
            result.textContent = 'Котики не завантажені.';
            return;
        }

        const cat = memeCats[Math.floor(Math.random() * memeCats.length)];

        result.innerHTML = `
            <h2>Ви схожі на: ${cat.name}</h2>
            <img src="${cat.imagePath}" alt="${cat.name}">
            <p>${cat.description}</p>
        `;
    });
});