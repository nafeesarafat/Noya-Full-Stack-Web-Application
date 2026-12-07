
document.addEventListener("DOMContentLoaded", function () {

    const sidebar = document.getElementById("adminSidebar");

    if (!sidebar) return;

    // =========================================
    // DROPDOWN NAVIGATION
    // =========================================

    const toggleButtons = sidebar.querySelectorAll("[data-nav-toggle]");
    const menus = sidebar.querySelectorAll("[data-nav-menu]");

    toggleButtons.forEach(button => {

        button.addEventListener("click", function () {

            if (sidebar.classList.contains("sn-sidebar-collapsed")) {
                return;
            }

            const menuName = this.dataset.navToggle;

            const targetMenu = sidebar.querySelector(
                `[data-nav-menu="${menuName}"]`
            );

            if (!targetMenu) return;

            const isOpen =
                targetMenu.classList.contains("sn-submenu-open");

            menus.forEach(menu => {
                menu.classList.remove("sn-submenu-open");
            });

            toggleButtons.forEach(toggle => {
                toggle.setAttribute("aria-expanded", "false");
            });

            if (!isOpen) {
                targetMenu.classList.add("sn-submenu-open");
                this.setAttribute("aria-expanded", "true");
            }

        });

    });


    // =========================================
    // SIDEBAR COLLAPSE
    // =========================================

    const collapseButton = sidebar.querySelector(
        ".sn-sidebar-collapse-toggle"
    );

    function setSidebarCollapsed(collapsed) {

        sidebar.classList.toggle(
            "sn-sidebar-collapsed",
            collapsed
        );

        document.body.classList.toggle(
            "sn-sidebar-collapsed",
            collapsed
        );

        if (collapseButton) {

            collapseButton.setAttribute(
                "aria-expanded",
                (!collapsed).toString()
            );

            collapseButton.setAttribute(
                "aria-label",
                collapsed ? "Expand sidebar" : "Collapse sidebar"
            );

            collapseButton.title = collapsed
                ? "Expand sidebar"
                : "Collapse sidebar";
        }

        if (collapsed) {

            menus.forEach(menu => {
                menu.classList.remove("sn-submenu-open");
            });

            toggleButtons.forEach(button => {
                button.setAttribute("aria-expanded", "false");
            });

        }
    }

    if (collapseButton) {

        collapseButton.addEventListener("click", function () {

            setSidebarCollapsed(
                !sidebar.classList.contains("sn-sidebar-collapsed")
            );

        });

    }


    // =========================================
    // SIDEBAR SEARCH
    // =========================================

    const searchInput = document.getElementById("sidebarSearch");

    if (searchInput) {

        searchInput.addEventListener("input", function () {

            const query = this.value.trim().toLowerCase();

            const groups = sidebar.querySelectorAll(".sn-nav-group");

            groups.forEach(group => {

                const items = group.querySelectorAll(
                    ".sn-nav-link, .sn-sub-link"
                );

                let groupHasMatch = false;

                items.forEach(item => {

                    const matches = item.textContent
                        .toLowerCase()
                        .includes(query);

                    if (!query || matches) {
                        item.style.display = "";
                        groupHasMatch = true;
                    } else {
                        item.style.display = "none";
                    }

                });

                // Hide the complete group when nothing matches.
                group.style.display = groupHasMatch ? "" : "none";

                // Open dropdowns when their submenu contains a match.
                if (query) {

                    const submenus = group.querySelectorAll(".sn-submenu");

                    submenus.forEach(menu => {

                        const matchingLink = Array.from(
                            menu.querySelectorAll(".sn-sub-link")
                        ).some(link =>
                            link.textContent.toLowerCase().includes(query)
                        );

                        if (matchingLink) {

                            menu.classList.add("sn-submenu-open");

                            const name = menu.dataset.navMenu;

                            const toggle = group.querySelector(
                                `[data-nav-toggle="${name}"]`
                            );

                            if (toggle) {
                                toggle.style.display = "";
                                toggle.setAttribute("aria-expanded", "true");
                            }

                        }

                    });

                } else {

                    // Restore original dropdown visibility.
                    group.querySelectorAll(".sn-submenu").forEach(menu => {
                        const name = menu.dataset.navMenu;

                        const toggle = group.querySelector(
                            `[data-nav-toggle="${name}"]`
                        );

                        if (toggle) {
                            toggle.setAttribute(
                                "aria-expanded",
                                menu.classList.contains("sn-submenu-open")
                                    ? "true"
                                    : "false"
                            );
                        }

                    });

                }

            });

        });

    }


    // =========================================
    // MOBILE SIDEBAR
    // =========================================

    const menuButton = document.getElementById("sidebarToggle");

    if (menuButton) {

        menuButton.addEventListener("click", function () {

            sidebar.classList.toggle("sn-sidebar-visible");

        });

        document.addEventListener("click", function (event) {

            if (
                !sidebar.contains(event.target) &&
                !menuButton.contains(event.target)
            ) {
                sidebar.classList.remove("sn-sidebar-visible");
            }

        });

    }

});
