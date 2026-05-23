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

window.autoScale = () => {
    const baseHeight = 1080;
    const el = document.querySelector(".viewport-scale");
    if (!el) return;

    // Always scale to fill the full screen height.
    // Width is set so that after scaling it exactly covers the screen width —
    // no letterbox bars on ultrawide or non-standard aspect ratios.
    const scale = window.innerHeight / baseHeight;
    const scaledWidth = Math.ceil(window.innerWidth / scale);

    el.style.width     = scaledWidth + 'px';
    el.style.transform = `scale(${scale})`;
};

window.toggleFullscreen = () => {
    if (!document.fullscreenElement) {
        document.documentElement.requestFullscreen().catch(() => {});
    } else {
        document.exitFullscreen().catch(() => {});
    }
};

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

    if (w < MIN_W || h < MIN_H) {
        overlay.classList.add('visible');
    } else {
        overlay.classList.remove('visible');
    }
};

window.addEventListener("load", () => { window.autoScale(); window.checkResolution(); });
window.addEventListener("resize", () => { window.autoScale(); window.checkResolution(); });

window.drawIslamicPattern = () => {
    const container = document.querySelector('.viewport-scale');
    if (!container) return;

    document.querySelector('.islamic-bg-layer')?.remove();

    const layer = document.createElement('div');
    layer.className = 'islamic-bg-layer';

    const shapes = [
        { size: 520, top: '-5%', left: '-4%' },
        { size: 360, top: '8%', left: '77%' },
        { size: 430, top: '56%', left: '80%' },
        { size: 320, top: '72%', left: '4%' },
        { size: 250, top: '42%', left: '41%' },
        { size: 200, top: '80%', left: '56%' }
    ];

    shapes.forEach(item => {
        const shape = document.createElement('div');
        shape.className = 'islamic-shape';

        const center = document.createElement('span');

        shape.style.width = `${item.size}px`;
        shape.style.height = `${item.size}px`;
        shape.style.top = item.top;
        shape.style.left = item.left;

        shape.appendChild(center);
        layer.appendChild(shape);
    });

    container.prepend(layer);
};
