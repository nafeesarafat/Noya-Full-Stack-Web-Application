/* =========================================================
   NOYA HOMEPAGE LOGIN POPUP + SUPPORT PANEL
========================================================= */
document.addEventListener("DOMContentLoaded", function () {
    // -----------------------------------------------------
    // 01. SUPPORT PANEL (existing behavior preserved)
    // -----------------------------------------------------
    const supportTrigger = document.getElementById("noyaSupportTrigger");
    const supportPanel = document.getElementById("noyaSupportPanel");
    const supportClose = document.getElementById("noyaSupportClose");

    if (supportTrigger && supportPanel) {
        supportTrigger.addEventListener("click", function () {
            supportPanel.hidden = !supportPanel.hidden;
        });
        supportClose?.addEventListener("click", function () {
            supportPanel.hidden = true;
        });
        document.addEventListener("click", function (event) {
            if (!supportPanel.hidden && !event.target.closest("#noyaSupportWidget")) {
                supportPanel.hidden = true;
            }
        });
        document.addEventListener("keydown", function (event) {
            if (event.key === "Escape") supportPanel.hidden = true;
        });
    }

    // -----------------------------------------------------
    // 02. PASSWORD SHOW / HIDE (popup and dynamic fields)
    // -----------------------------------------------------
    document.addEventListener("click", function (event) {
        const toggle = event.target.closest(".auth-toggle");
        if (!toggle) return;
        const targetId = toggle.getAttribute("data-target");
        const input = targetId ? document.getElementById(targetId) : null;
        if (!input || !input.matches("input")) return;

        const show = input.type === "password";
        input.type = show ? "text" : "password";
        toggle.textContent = show ? "Hide" : "Show";
        toggle.setAttribute("aria-pressed", show ? "true" : "false");
    });

    // -----------------------------------------------------
    // 03. POPUP ELEMENTS
    // -----------------------------------------------------
    const modal = document.getElementById("homeLoginModal");
    const openButton = document.getElementById("openLoginPopup");
    const closeButton = document.getElementById("closeLoginPopup");
    const form = document.getElementById("popupLoginForm");
    const errorBox = document.getElementById("popupLoginError");
    const submitButton = document.getElementById("popupLoginSubmit");
    const emailInput = document.getElementById("popupEmail");

    if (!modal || !openButton || !closeButton || !form || !submitButton) return;

    let previousFocus = null;

    function clearError() {
        if (!errorBox) return;
        errorBox.textContent = "";
        errorBox.hidden = true;
    }

    function showError(message) {
        if (!errorBox) return;
        errorBox.textContent = (message || "Unable to sign in. Please try again.").trim();
        errorBox.hidden = false;
    }

    function openPopup() {
        previousFocus = document.activeElement;
        modal.hidden = false;
        modal.setAttribute("aria-hidden", "false");
        document.body.style.overflow = "hidden";
        clearError();
        window.setTimeout(function () { emailInput?.focus(); }, 80);
    }

    function closePopup() {
        modal.hidden = true;
        modal.setAttribute("aria-hidden", "true");
        document.body.style.overflow = "";
        if (previousFocus && typeof previousFocus.focus === "function") previousFocus.focus();
    }

    openButton.addEventListener("click", openPopup);
    closeButton.addEventListener("click", closePopup);
    modal.addEventListener("click", function (event) {
        if (event.target === modal) closePopup();
    });
    document.addEventListener("keydown", function (event) {
        if (event.key === "Escape" && !modal.hidden) closePopup();
    });

    // -----------------------------------------------------
    // 04. AJAX LOGIN
    // -----------------------------------------------------
    form.addEventListener("submit", async function (event) {
        event.preventDefault();
        clearError();

        if (!form.reportValidity()) return;

        const originalText = submitButton.textContent.trim() || "Sign In";
        submitButton.disabled = true;
        submitButton.textContent = "Signing in...";

        try {
            const response = await fetch(form.action || "/login", {
                method: "POST",
                body: new FormData(form),
                credentials: "same-origin",
                redirect: "follow",
                headers: {
                    "X-Requested-With": "XMLHttpRequest",
                    "Accept": "text/html"
                }
            });

            // Successful Razor Page redirect (customer or admin).
            if (response.redirected) {
                window.location.assign(response.url);
                return;
            }

            const responseText = await response.text();
            const parsed = new DOMParser().parseFromString(responseText, "text/html");

            // The login Page() response renders the server-side Model.Message here.
            const serverMessage = parsed.querySelector(
                ".auth-message.auth-error, [role='alert'].auth-error"
            );
            if (serverMessage && serverMessage.textContent.trim()) {
                showError(serverMessage.textContent.trim());
                return;
            }

            // ModelState field and summary errors.
            const validationSummary = parsed.querySelector(
                ".validation-summary-errors, .field-validation-error"
            );
            if (validationSummary && validationSummary.textContent.trim()) {
                showError(validationSummary.textContent.trim());
                return;
            }

            if (response.status === 400) {
                showError("Your login request could not be verified. Refresh the page and try again.");
                return;
            }
            if (response.status === 401 || response.status === 403) {
                showError("Invalid email or password. Please try again.");
                return;
            }
            if (!response.ok) {
                showError("Login failed (" + response.status + "). Please try again.");
                return;
            }

            showError("Login was not completed. Please check your email and password.");
        } catch (error) {
            console.error("NOYA popup login failed:", error);
            showError("Cannot connect to the server. Check that the website and API server are running.");
        } finally {
            submitButton.disabled = false;
            submitButton.textContent = originalText;
        }
    });

    // Clear stale message while credentials are being corrected.
    form.querySelectorAll("input").forEach(function (input) {
        input.addEventListener("input", clearError);
    });
});
