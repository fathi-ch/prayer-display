window.autoScale = () => {
    const baseWidth = 1920;
    const baseHeight = 1080;

    const scale = Math.min(
        window.innerWidth / baseWidth,
        window.innerHeight / baseHeight
    );

    const el = document.querySelector(".viewport-scale");
    if (el) el.style.transform = `scale(${scale})`;
};

window.toggleFullscreen = () => {
    if (!document.fullscreenElement) {
        document.documentElement.requestFullscreen();
    } else {
        document.exitFullscreen();
    }
};

window.addEventListener("load", window.autoScale);
window.addEventListener("resize", window.autoScale);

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
