
document.addEventListener("DOMContentLoaded", function () {

    const modal = document.getElementById("homeLoginModal");
    const openButton = document.getElementById("openLoginPopup");
    const closeButton = document.getElementById("closeLoginPopup");

    if (!modal || !openButton || !closeButton) {
        return;
    }

    const emailInput = document.getElementById("popupEmail");

    // OPEN POPUP
    function openLoginPopup() {
        modal.hidden = false;
        modal.setAttribute("aria-hidden", "false");

        document.body.style.overflow = "hidden";

        if (emailInput) {
            setTimeout(function () {
                emailInput.focus();
            }, 100);
        }
    }

    // CLOSE POPUP
    function closeLoginPopup() {
        modal.hidden = true;
        modal.setAttribute("aria-hidden", "true");

        document.body.style.overflow = "";
    }

    // Navbar Login click
    openButton.addEventListener("click", openLoginPopup);

    // Close button click
    closeButton.addEventListener("click", closeLoginPopup);

    // Click outside the blue card
    modal.addEventListener("click", function (event) {
        if (event.target === modal) {
            closeLoginPopup();
        }
    });

    // ESC key
    document.addEventListener("keydown", function (event) {
        if (event.key === "Escape" && !modal.hidden) {
            closeLoginPopup();
        }
    });

});
