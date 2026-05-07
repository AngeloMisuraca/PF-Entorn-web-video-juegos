// Lee los parametros que vienen en la URL, por ejemplo filtros de consola, genero o juego.
const searchParams = new URLSearchParams(window.location.search);

// Comprueba si la URL tiene algun filtro con valor escrito.
const hasSearchQuery = ["nombreConsola", "nombreGenero", "nombreJuego", "plataformaId", "generoId"]
    .some((name) => {
        if (!searchParams.has(name)) {
            return false;
        }

        const value = searchParams.get(name);

        if (value === null) {
            return false;
        }

        return value.trim().length > 0;
    });

// Obtiene informacion de como se ha cargado la pagina: entrada normal, recarga, etc.
const navigationEntry = performance.getEntriesByType("navigation")[0];

// Si el usuario recarga una pagina con filtros activos, limpia la URL para volver al inicio sin filtros.
if (hasSearchQuery && navigationEntry !== undefined && navigationEntry.type === "reload") {
    window.location.replace(window.location.pathname);
}

// Busca el boton que cambia entre modo claro y modo oscuro.
const themeToggle = document.getElementById("themeToggle");
let themeToggleText = null;

// Si el boton existe, busca dentro de el el texto que muestra "Dia" o "Noche".
if (themeToggle !== null) {
    themeToggleText = themeToggle.querySelector(".theme-toggle-text");
}

// Sincroniza el texto y el estado accesible del boton con el tema actual.
function syncThemeToggle() {
    const isDark = document.documentElement.dataset.theme === "dark";

    if (themeToggle) {
        themeToggle.setAttribute("aria-pressed", String(isDark));
    }

    if (themeToggleText) {
        if (isDark) {
            themeToggleText.textContent = "Dia";
        } else {
            themeToggleText.textContent = "Noche";
        }
    }
}

// Activa el cambio de tema cuando el usuario pulsa el boton.
if (themeToggle !== null) {
    themeToggle.addEventListener("click", () => {
        const isDark = document.documentElement.dataset.theme === "dark";

        // Si ya esta en modo oscuro, vuelve al modo claro y guarda la preferencia.
        if (isDark) {
            delete document.documentElement.dataset.theme;
            localStorage.setItem("theme", "light");
        } else {
            // Si esta en modo claro, activa el modo oscuro y guarda la preferencia.
            document.documentElement.dataset.theme = "dark";
            localStorage.setItem("theme", "dark");
        }

        syncThemeToggle();
    });
}

// Ajusta el boton al cargar la pagina para que coincida con el tema guardado.
syncThemeToggle();
