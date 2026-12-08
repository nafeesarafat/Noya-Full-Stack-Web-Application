(function applySavedThemeEarly() {

    try {
        if (document.body &&
            localStorage.getItem("noya-store-dark-mode") === "dark") {

            document.body.classList.add("noya-dark-mode");
        }
    }
    catch (error) {
        /* localStorage unavailable: stay on the light theme */
    }

})();

document.addEventListener("DOMContentLoaded", function () {

    const button = document.getElementById("storeThemeToggle");

    if (!button) return;

    const storageKey = "noya-store-dark-mode";

    const body = document.body;

    function applyTheme(isDark) {

        body.classList.toggle("noya-dark-mode", isDark);

        button.innerHTML = isDark
            ? '<i data-lucide="sun"></i>'
            : '<i data-lucide="moon"></i>';

        button.title = isDark
            ? "Switch to light mode"
            : "Switch to dark mode";

        button.setAttribute(
            "aria-label",
            button.title
        );

        try {
            localStorage.setItem(
                storageKey,
                isDark ? "dark" : "light"
            );
        }
        catch (error) {
            console.warn("Theme preference could not be saved.");
        }

        if (window.lucide) {
            window.lucide.createIcons();
        }
    }

    // Restore saved theme

    let savedTheme = "light";

    try {
        savedTheme =
            localStorage.getItem(storageKey) || "light";
    }
    catch (error) {
        console.warn("Theme preference could not be restored.");
    }

    applyTheme(savedTheme === "dark");

    // Toggle

    button.addEventListener("click", function () {

        const isDark =
            !body.classList.contains("noya-dark-mode");

        applyTheme(isDark);

    });

});