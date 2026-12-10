// ── Screen / window management ────────────────────────────────────────────────

window.getPreferredScreen = () => parseInt(localStorage.getItem('preferredScreen') ?? '0', 10);
window.setPreferredScreen = (index) => localStorage.setItem('preferredScreen', index.toString());

// Returns an array of screen descriptors when the Window Management API is
// available and permission is granted; an empty array if permission was denied;
// null if the API is not supported by this browser.
window.getAvailableScreens = async () => {
    if (!('getScreenDetails' in window)) return null;
    try {
        const details = await window.getScreenDetails();
        return details.screens.map((s, i) => ({
            index:     i,
            label:     s.label || (s.isPrimary ? 'Primary Display' : `Display ${i + 1}`),
            width:     s.width,
            height:    s.height,
            isPrimary: s.isPrimary,
            availLeft: s.availLeft ?? s.left ?? 0,
            availTop:  s.availTop  ?? s.top  ?? 0,
        }));
    } catch (err) {
        if (err.name === 'NotAllowedError') return [];  // user denied permission
        return null;
    }
};

// Open the display page in a new popup window positioned on the given screen.
// Falls back to the current screen size if the Window Management API is
// unavailable or the screenIndex is out of range.
window.openDisplayOnScreen = async (screenIndex) => {
    let left = 0, top = 0, w = window.screen.width, h = window.screen.height;

    if ('getScreenDetails' in window) {
        try {
            const details = await window.getScreenDetails();
            const s = details.screens[screenIndex];
            if (s) {
                left = s.availLeft ?? s.left ?? 0;
                top  = s.availTop  ?? s.top  ?? 0;
                w    = s.width;
                h    = s.height;
            }
        } catch { /* fall through to current-screen values */ }
    }

    const popup = window.open(
        '/', 'prayer-display',
        `left=${left},top=${top},width=${w},height=${h},popup=1,menubar=no,toolbar=no,location=no,status=no`
    );
    if (popup) {
        popup.addEventListener('load', () => {
            popup.document.documentElement.requestFullscreen?.().catch(() => {});
        }, { once: true });
    }
};

// ── Language ──────────────────────────────────────────────────────────────────

window.getLang = () => localStorage.getItem('lang') ?? 'ar';
window.setLang = (lang) => localStorage.setItem('lang', lang);

window.getHijriOffset = () => parseInt(localStorage.getItem('hijriOffset') ?? '0', 10);
window.setHijriOffset = (val) => localStorage.setItem('hijriOffset', val.toString());

// Notify the display page when the admin tab changes hijriOffset.
// The browser 'storage' event fires in every tab EXCEPT the one that wrote the value.
window.watchHijriOffset = (dotnetRef) => {
    window._hijriOffsetRef = dotnetRef;
    window.addEventListener('storage', (e) => {
        if (e.key === 'hijriOffset' && window._hijriOffsetRef) {
            window._hijriOffsetRef.invokeMethodAsync('OnHijriOffsetChanged',
                parseInt(e.newValue ?? '0', 10));
        }
    });
};
window.stopWatchingHijriOffset = () => { window._hijriOffsetRef = null; };

// Layout is designed at 1080px tall and needs at least 1440px of width.
// Scale by height, or by width on narrow/portrait screens, then size the
// layout box so it covers the screen exactly — no clipping, no letterbox.
// Values live on <html> as CSS variables, so every .viewport-scale Blazor
// re-creates (e.g. after the iqama/prayer screens) is scaled automatically.
window.autoScale = () => {
    const baseHeight = 1080;
    const minWidth   = 1440;
    const w = window.innerWidth, h = window.innerHeight;
    const scale = Math.min(h / baseHeight, w / minWidth);

    const root = document.documentElement.style;
    root.setProperty('--vs-scale', scale);
    root.setProperty('--vs-w', Math.ceil(w / scale) + 'px');
    root.setProperty('--vs-h', Math.ceil(h / scale) + 'px');
};
window.autoScale();

// Double-click enters fullscreen. Right-click → "Exit" leaves it (Esc also works).
window.enterFullscreen = () => {
    if (!document.fullscreenElement) {
        document.documentElement.requestFullscreen().catch(() => {});
    }
};

// Right-click while fullscreen shows a one-item menu at the cursor.
// Outside fullscreen the browser's own context menu is left alone.
const fsMenu = document.createElement('button');
fsMenu.id = 'fs-menu';
fsMenu.hidden = true;
fsMenu.onclick = () => document.exitFullscreen().catch(() => {});
document.addEventListener('contextmenu', (e) => {
    if (!document.fullscreenElement) return;
    e.preventDefault();
    fsMenu.textContent = window.getLang() === 'ar' ? 'خروج من ملء الشاشة' : 'Exit full screen';
    fsMenu.hidden = false;
    document.body.append(fsMenu);
    fsMenu.style.left = Math.min(e.clientX, window.innerWidth  - fsMenu.offsetWidth)  + 'px';
    fsMenu.style.top  = Math.min(e.clientY, window.innerHeight - fsMenu.offsetHeight) + 'px';
});
document.addEventListener('click', (e) => { if (e.target !== fsMenu) fsMenu.hidden = true; });
document.addEventListener('fullscreenchange', () => { fsMenu.hidden = true; });

// Prod mode: go fullscreen on the very first user interaction.
// Dev mode: just leave it — double-click still toggles.
// Navigation link clicks are ignored so they don't steal the fullscreen trigger.
window.initAutoFullscreen = () => {
    if (document.fullscreenElement) return;
    const handler = (e) => {
        if (e.target && e.target.closest('a[href]')) return;
        document.removeEventListener('click', handler);
        document.removeEventListener('keydown', handler);
        if (!document.fullscreenElement) {
            document.documentElement.requestFullscreen().catch(() => {});
        }
    };
    document.addEventListener('click', handler);
    document.addEventListener('keydown', handler);
};

window.checkResolution = () => {
    const MIN_W = 1280;
    const MIN_H = 720;

    const w = window.screen.width;
    const h = window.screen.height;

    const overlay = document.getElementById('resolution-warning');
    if (!overlay) return;

    const currentEl = overlay.querySelector('.res-current');
    if (currentEl) currentEl.textContent = `${w} × ${h}`;

    // Orientation-agnostic: a 1080×1920 portrait screen is fine.
    if (Math.max(w, h) < MIN_W || Math.min(w, h) < MIN_H) {
        overlay.classList.add('visible');
    } else {
        overlay.classList.remove('visible');
    }
};

window.addEventListener("load", () => { window.autoScale(); window.checkResolution(); });
window.addEventListener("resize", () => { window.autoScale(); window.checkResolution(); });

