
document.addEventListener("DOMContentLoaded", function () {

    const sidebar = document.getElementById("adminSidebar");

    if (!sidebar) return;

    const collapseButton = sidebar.querySelector(
        ".sn-sidebar-collapse-toggle"
    );

    // SIDEBAR COLLAPSE
    if (collapseButton) {

        collapseButton.addEventListener("click", function () {

            const collapsed = sidebar.classList.toggle(
                "sn-sidebar-collapsed"
            );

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

            if (sidebar.classList.contains("sn-sidebar-collapsed")) {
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
