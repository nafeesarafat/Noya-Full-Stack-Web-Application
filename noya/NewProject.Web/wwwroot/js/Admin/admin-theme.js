
document.addEventListener("DOMContentLoaded", function () {

    const mainWrapper = document.querySelector(
        ".sn-main-wrapper"
    );

    const themeOptions = document.querySelectorAll(
        'input[name="noyaTheme"]'
    );

    const storageKey = "noya-admin-wallpaper";

    if (!mainWrapper) return;


    // Apply wallpaper
    function applyTheme(url) {

        const selectedOption = Array.from(themeOptions)
            .find(option => option.value === url);

        // Invalid or deleted wallpaper
        if (!selectedOption) {
            url = "default";
        }

        if (url === "default") {

            mainWrapper.style.backgroundImage = "none";

        } else {

            mainWrapper.style.backgroundImage =
                `url("${url}")`;

        }

        // Update selected option
        themeOptions.forEach(option => {

            option.checked = option.value === url;

        });

        // Save selection
        try {
            localStorage.setItem(storageKey, url);
        } catch (error) {
            console.warn("Theme could not be saved.", error);
        }
    }


    // Restore saved wallpaper
    let savedTheme = "default";

    try {
        savedTheme =
            localStorage.getItem(storageKey) || "default";
    } catch (error) {
        console.warn("Theme could not be restored.", error);
    }

    applyTheme(savedTheme);


    // Wallpaper selection
    themeOptions.forEach(option => {

        option.addEventListener("change", function () {

            if (this.checked) {
                applyTheme(this.value);
            }

        });

    });

});
