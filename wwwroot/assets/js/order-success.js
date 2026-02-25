function getQueryParam(name) {
    const url = new URL(window.location.href);
    return url.searchParams.get(name);
}

document.addEventListener('DOMContentLoaded', () => {
    const orderId = getQueryParam('orderId');
    const total = getQueryParam('total');

    const idEl = document.getElementById('order-id');
    const totalEl = document.getElementById('order-total');

    if (idEl) idEl.textContent = orderId ? `№${orderId}` : '—';
    if (totalEl) totalEl.textContent = total && total.trim().length ? total : '—';
});