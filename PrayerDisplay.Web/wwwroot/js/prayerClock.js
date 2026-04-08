window.prayerClock = {
    start: function (targetIso) {

        const target = new Date(targetIso);

        function tick() {

            const now = new Date();

            // NOW clock
            const nowEl = document.getElementById("now");
            if (nowEl) {
                nowEl.textContent = now.toLocaleTimeString("en-GB", { hour12: false });
            }

            // COUNTDOWN
            const cdEl = document.getElementById("countdown");

            if (cdEl) {
                const diff = target - now;

                if (diff <= 0) {
                    cdEl.textContent = "START";
                    return;
                }

                const totalSec = Math.floor(diff / 1000);
                const h = Math.floor(totalSec / 3600);
                const m = Math.floor((totalSec % 3600) / 60);
                const s = totalSec % 60;

                if (h > 0) {
                    cdEl.textContent =
                        String(h).padStart(2, '0') + ":" +
                        String(m).padStart(2, '0') + ":" +
                        String(s).padStart(2, '0');
                } else {
                    cdEl.textContent =
                        String(m).padStart(2, '0') + ":" +
                        String(s).padStart(2, '0');
                }
            }

            requestAnimationFrame(tick); // ultra smooth
        }

        tick();
    }
};