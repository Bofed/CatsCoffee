const AUTH_CACHE_KEY = 'catscoffee_me_cache';
const AUTH_CACHE_TTL_MS = 30_000;

export function getCachedMe() {
    try {
        const raw = sessionStorage.getItem(AUTH_CACHE_KEY);
        if (!raw) return null;
        const obj = JSON.parse(raw);
        if (Date.now() - obj.t > AUTH_CACHE_TTL_MS) return null;
        return obj.v;
    } catch { return null; }
}

export function setCachedMe(v) {
    try {
        sessionStorage.setItem(AUTH_CACHE_KEY, JSON.stringify({ t: Date.now(), v }));
    } catch { }
}