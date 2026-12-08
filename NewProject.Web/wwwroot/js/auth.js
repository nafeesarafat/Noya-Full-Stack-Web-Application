/* =========================================================
   NOYA AUTH PAGE INTERACTIONS
   Event delegation supports all auth forms and password fields.
========================================================= */
document.addEventListener("click", function (event) {
    const toggle = event.target.closest(".auth-toggle");
    if (!toggle) return;

    const targetId = toggle.getAttribute("data-target");
    if (!targetId) return;

    const input = document.getElementById(targetId);
    if (!input || !input.matches("input")) return;

    const show = input.type === "password";
    input.type = show ? "text" : "password";
    toggle.textContent = show ? "Hide" : "Show";
    toggle.setAttribute("aria-pressed", show ? "true" : "false");
});
