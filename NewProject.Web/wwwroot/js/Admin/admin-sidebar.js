
document.addEventListener("DOMContentLoaded", function () {

    const sidebar = document.getElementById("adminSidebar");

    if (!sidebar) return;

    const collapseButton = sidebar.querySelector(
        ".sn-sidebar-collapse-toggle"
    );

    // SIDEBAR COLLAPSE
    if (collapseButton) {

        collapseButton.addEventListener("click", function () {

            const collapsed = sidebar.classList.toggle("collapsed");

            document.body.classList.toggle(
                "sn-sidebar-collapsed",
                collapsed
            );

            collapseButton.setAttribute(
                "aria-expanded",
                String(!collapsed)
            );

            collapseButton.setAttribute(
                "aria-label",
                collapsed ? "Expand sidebar" : "Collapse sidebar"
            );

            collapseButton.setAttribute(
                "title",
                collapsed ? "Expand sidebar" : "Collapse sidebar"
            );

        });

    }

    // DROPDOWN MENUS
    const toggles = sidebar.querySelectorAll("[data-nav-toggle]");

    toggles.forEach(function (toggle) {

        toggle.addEventListener("click", function () {

            if (sidebar.classList.contains("collapsed")) {
                return;     
            }

            const menuName = toggle.dataset.navToggle;

            const menu = sidebar.querySelector(
                `[data-nav-menu="${menuName}"]`
            );

            if (!menu) return;

            const isOpen = toggle.getAttribute("aria-expanded") === "true";

            // Close other menus
            toggles.forEach(function (otherToggle) {

                const otherName = otherToggle.dataset.navToggle;

                const otherMenu = sidebar.querySelector(
                    `[data-nav-menu="${otherName}"]`
                );

                otherToggle.setAttribute("aria-expanded", "false");

                if (otherMenu) {
                    otherMenu.classList.remove("sn-submenu-open");
                }

            });

            // Toggle selected menu
            if (!isOpen) {

                toggle.setAttribute("aria-expanded", "true");

                menu.classList.add("sn-submenu-open");

            }

        });

    });

    // SIDEBAR SEARCH
    const searchInput = document.getElementById("sidebarSearch");

    if (searchInput) {

        searchInput.addEventListener("input", function () {

            const searchValue = this.value
                .trim()
                .toLowerCase();

            const groups = sidebar.querySelectorAll(".sn-nav-group");

            groups.forEach(function (group) {

                const links = group.querySelectorAll(
                    ".sn-nav-link, .sn-sub-link"
                );

                let groupHasMatch = false;

                links.forEach(function (link) {

                    const text = link.textContent.toLowerCase();

                    const matches = text.includes(searchValue);

                    if (searchValue) {

                        if (link.classList.contains("sn-sub-link")) {
                            link.style.display = matches ? "flex" : "none";

                            if (matches) groupHasMatch = true;

                        } else {

                            link.style.display = matches ? "flex" : "none";

                            if (matches) groupHasMatch = true;

                        }

                    } else {

                        link.style.display = "";

                    }

                });

                const submenu = group.querySelector(".sn-submenu");

                if (submenu && searchValue) {

                    const hasSubmenuMatch = Array.from(
                        submenu.querySelectorAll(".sn-sub-link")
                    ).some(link =>
                        link.textContent.toLowerCase().includes(searchValue)
                    );

                    if (hasSubmenuMatch) {

                        submenu.classList.add("sn-submenu-open");

                        const toggle = group.querySelector("[data-nav-toggle]");

                        if (toggle) {
                            toggle.setAttribute("aria-expanded", "true");
                        }

                    }

                } else if (submenu && !searchValue) {

                    const toggle = group.querySelector("[data-nav-toggle]");

                    const menuName = toggle?.dataset.navToggle;

                    const initiallyOpen = menuName &&
                        sidebar.querySelector(
                            `[data-nav-menu="${menuName}"]`
                        )?.classList.contains("sn-submenu-open");

                    submenu.classList.toggle(
                        "sn-submenu-open",
                        Boolean(initiallyOpen)
                    );

                    if (toggle) {
                        toggle.setAttribute(
                            "aria-expanded",
                            String(Boolean(initiallyOpen))
                        );
                    }

                }

                const heading = group.querySelector(".sn-nav-heading");

                if (heading) {
                    group.style.display =
                        !searchValue || groupHasMatch ? "" : "none";
                }

            });

        });

        // Ctrl + K / Cmd + K
        document.addEventListener("keydown", function (event) {

            if ((event.ctrlKey || event.metaKey) &&
                event.key.toLowerCase() === "k") {

                event.preventDefault();

                searchInput.focus();

            }

            if (event.key === "Escape" &&
                document.activeElement === searchInput) {

                searchInput.value = "";
                searchInput.dispatchEvent(
                    new Event("input", { bubbles: true })
                );

                searchInput.blur();

            }

        });

    }

    // MOBILE SIDEBAR SUPPORT
    document.addEventListener("keydown", function (event) {

        if (event.key === "Escape") {
            sidebar.classList.remove("sn-sidebar-visible");
        }

    });

});


// ============================================
// NOYA SUPPORT NOTIFICATION SYSTEM
// ============================================

const supportBadge = document.getElementById(
    "snSupportUnreadBadge"
);

const supportUrl = "/admin/support?handler=Unread";

let previousUnreadCount = null;
let supportToastTimer = null;


// CREATE TOAST
function showSupportToast(count) {

    let toast = document.getElementById(
        "snSupportNotificationToast"
    );

    if (!toast) {

        toast = document.createElement("div");

        toast.id = "snSupportNotificationToast";
        toast.className = "sn-support-toast";

        toast.innerHTML = `
            <div class="sn-support-toast-icon">
                <i class="fa-solid fa-headset"></i>
            </div>

            <div class="sn-support-toast-content">
                <strong>New Support Message</strong>
                <span class="sn-support-toast-message"></span>
            </div>

            <button type="button"
                    class="sn-support-toast-close"
                    aria-label="Close notification">
                &times;
            </button>
        `;

        document.body.appendChild(toast);

        toast.querySelector(
            ".sn-support-toast-close"
        ).addEventListener("click", () => {
            toast.classList.remove("show");
        });
    }

    toast.querySelector(
        ".sn-support-toast-message"
    ).textContent =
        `You have ${count} unread customer message${count === 1 ? "" : "s"}.`;

    toast.classList.add("show");

    clearTimeout(supportToastTimer);

    supportToastTimer = setTimeout(() => {
        toast.classList.remove("show");
    }, 5000);
}


// UPDATE SIDEBAR BADGE
function updateSupportBadge(count) {

    if (!supportBadge) return;

    supportBadge.textContent =
        count > 99 ? "99+" : String(count);

    supportBadge.hidden = count <= 0;
}


// CHECK UNREAD MESSAGES
async function checkSupportNotifications() {

    try {

        const response = await fetch(supportUrl, {
            method: "GET",
            credentials: "same-origin",
            cache: "no-store",
            headers: {
                "Accept": "application/json"
            }
        });

        if (!response.ok) return;

        const data = await response.json();

        const unread = Math.max(
            0,
            Number(data.unread) || 0
        );

        updateSupportBadge(unread);

        // Initial load: show badge without old-message popup.
        if (previousUnreadCount === null) {
            previousUnreadCount = unread;
            return;
        }

        // Notify only when unread count increases.
        if (unread > previousUnreadCount) {
            showSupportToast(unread);
        }

        previousUnreadCount = unread;

    } catch (error) {

        console.error(
            "Support notification error:",
            error
        );

    }
}


// INITIAL CHECK
checkSupportNotifications();


// AUTO REFRESH EVERY 5 SECONDS
const supportNotificationInterval = setInterval(
    checkSupportNotifications,
    5000
);