// Leaflet route modal for Cats & Coffee

// Координати котокафе тепер з БД
let cafe = null;

async function loadCafe() {
    const resp = await fetch('/api/cafe-locations/active', { cache: 'no-store' });
    if (!resp.ok) throw new Error('Не вдалося завантажити координати кафе (HTTP ' + resp.status + ')');
    cafe = await resp.json(); // { lat, lon, name, address, ... }
}
// DOM
const modal = document.getElementById('routeModal');
const openBtn = document.getElementById('openRouteModal');
const closeBtn = document.getElementById('closeRouteModal');

const btnBuild = document.getElementById('btnBuildRoute');
const statusEl = document.getElementById('routeStatus');

let map = null;
let cafeMarker = null;
let userMarker = null;
let routeLine = null;

function setStatus(t) {
    statusEl.textContent = t || '';
}

function ensureMap() {
    if (map) return;
    if (!cafe) throw new Error("CafeLocation not loaded");

    map = L.map('routeMap', { zoomControl: true }).setView([cafe.lat, cafe.lon], 15);

    L.tileLayer('https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png', {
        maxZoom: 19,
        attribution: '&copy; OpenStreetMap contributors'
    }).addTo(map);

    cafeMarker = L.marker([cafe.lat, cafe.lon]).addTo(map)
        .bindPopup("Котокафе (Cats & Coffee)")
        .openPopup();
}

async function openModal() {
    document.body.classList.add('modal-open');
    modal.classList.add('is-open');
    modal.setAttribute('aria-hidden', 'false');

    try {
        if (!cafe) {
            setStatus("Завантажую координати кафе…");
            await loadCafe();
        }

        ensureMap();
        setStatus("");

        setTimeout(() => map.invalidateSize(), 60);
    } catch (e) {
        setStatus("Помилка: " + (e?.message || e));
    }
}
function closeModal() {
    modal.classList.remove('is-open');
    modal.setAttribute('aria-hidden', 'true');
    document.body.classList.remove('modal-open');
}

function onBackdropClick(e) {
    if (e.target && e.target.dataset && e.target.dataset.close === 'true') closeModal();
}

function onEsc(e) {
    if (e.key === 'Escape' && modal.classList.contains('is-open')) closeModal();
}

// OSRM route build
async function buildRoute(userLat, userLon) {
    const url =
        `https://router.project-osrm.org/route/v1/driving/` +
        `${userLon},${userLat};${cafe.lon},${cafe.lat}` +
        `?overview=full&geometries=geojson`;

    const resp = await fetch(url);
    if (!resp.ok) throw new Error("OSRM HTTP " + resp.status);

    const data = await resp.json();
    if (!data.routes || !data.routes.length) throw new Error("Маршрут не знайдено");

    const coords = data.routes[0].geometry.coordinates;
    const latlngs = coords.map(c => [c[1], c[0]]);

    if (routeLine) map.removeLayer(routeLine);
    routeLine = L.polyline(latlngs, { color: "#1e40af", weight: 5, opacity: .9 }).addTo(map);

    map.fitBounds(routeLine.getBounds(), { padding: [20, 20] });

    const km = (data.routes[0].distance / 1000).toFixed(2);
    const min = Math.round(data.routes[0].duration / 60);
    setStatus(`Дистанція: ${km} км, час: ${min} хв`);
}

// Wire events (захист якщо елементів нема)
if (openBtn) openBtn.addEventListener('click', openModal);
if (closeBtn) closeBtn.addEventListener('click', closeModal);
if (modal) modal.addEventListener('click', onBackdropClick);
document.addEventListener('keydown', onEsc);

if (btnBuild) {
    btnBuild.addEventListener('click', () => {
        ensureMap();
        setStatus("Запитую геолокацію…");

        if (!navigator.geolocation) {
            setStatus("Геолокація недоступна в браузері");
            return;
        }

        navigator.geolocation.getCurrentPosition(async (pos) => {
            const userLat = pos.coords.latitude;
            const userLon = pos.coords.longitude;

            if (userMarker) map.removeLayer(userMarker);
            userMarker = L.marker([userLat, userLon]).addTo(map).bindPopup("Ви").openPopup();

            setStatus("Будую маршрут…");
            try {
                await buildRoute(userLat, userLon);
            } catch (err) {
                setStatus("Помилка: " + (err?.message || err));
            }
        }, (err) => {
            setStatus("Не вдалося отримати геолокацію: " + (err?.message || err));
        }, { enableHighAccuracy: true, timeout: 10000 });
    });
}