const searchParams = new URLSearchParams(window.location.search);
const hasSearchQuery = ["nombreConsola", "nombreGenero", "nombreJuego", "plataformaId", "generoId"]
    .some((name) => searchParams.has(name) && searchParams.get(name)?.trim());
const navigationEntry = performance.getEntriesByType("navigation")[0];

if (hasSearchQuery && navigationEntry?.type === "reload") {
    window.location.replace(window.location.pathname);
}

const themeToggle = document.getElementById("themeToggle");
const themeToggleText = themeToggle?.querySelector(".theme-toggle-text");

function syncThemeToggle() {
    const isDark = document.documentElement.dataset.theme === "dark";

    if (themeToggle) {
        themeToggle.setAttribute("aria-pressed", String(isDark));
    }

    if (themeToggleText) {
        themeToggleText.textContent = isDark ? "Dia" : "Noche";
    }
}

themeToggle?.addEventListener("click", () => {
    const isDark = document.documentElement.dataset.theme === "dark";

    if (isDark) {
        delete document.documentElement.dataset.theme;
        localStorage.setItem("theme", "light");
    } else {
        document.documentElement.dataset.theme = "dark";
        localStorage.setItem("theme", "dark");
    }

    syncThemeToggle();
});

syncThemeToggle();
