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