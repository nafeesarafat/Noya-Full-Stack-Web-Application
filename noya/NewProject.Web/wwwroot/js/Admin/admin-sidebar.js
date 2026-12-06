document.addEventListener("DOMContentLoaded", function () {

    // EXPAND / COLLAPSE SIDEBAR MENUS

    const toggleButtons = document.querySelectorAll(
        "[data-nav-toggle]"
    );

    toggleButtons.forEach(button => {

        button.addEventListener("click", function () {

            const menuName = this.dataset.navToggle;

            const submenu = document.querySelector(
                `[data-nav-menu="${menuName}"]`
            );

            if (!submenu) return;

            const isExpanded =
                this.getAttribute("aria-expanded") === "true";

            this.setAttribute(
                "aria-expanded",
                (!isExpanded).toString()
            );

            submenu.classList.toggle(
                "sn-submenu-open",
                !isExpanded
            );

        });

    });


    // MOBILE SIDEBAR

    const sidebar = document.getElementById("adminSidebar");

    const menuButton = document.getElementById("sidebarToggle");

    const collapseButton = document.querySelector(
        ".sn-sidebar-collapse-toggle"
    );

    const setSidebarCollapsed = function (isCollapsed) {
        document.body.classList.toggle(
            "sn-sidebar-collapsed",
            isCollapsed
        );

        sidebar.classList.toggle(
            "sn-sidebar-collapsed",
            isCollapsed
        );

        if (collapseButton) {
            collapseButton.setAttribute(
                "aria-expanded",
                (!isCollapsed).toString()
            );
            collapseButton.setAttribute(
                "aria-label",
                isCollapsed ? "Expand sidebar" : "Collapse sidebar"
            );
            collapseButton.title = isCollapsed
                ? "Expand sidebar"
                : "Collapse sidebar";
        }
    };

    if (sidebar) {
        sidebar.querySelectorAll(
            ".sn-nav-link, .sn-sub-link, .sn-brand-link"
        ).forEach(link => {
            if (link.classList.contains("sn-brand-link")) {
                link.title = "NOYA";
                return;
            }

            const label = link.querySelector("span:last-of-type")
                ?.textContent.trim();

            if (label) link.title = label;
        });
    }

    if (sidebar && collapseButton) {
        collapseButton.addEventListener("click", function () {
            setSidebarCollapsed(
                !sidebar.classList.contains("sn-sidebar-collapsed")
            );
        });
    }

    if (sidebar && menuButton) {

        menuButton.addEventListener("click", function () {

            sidebar.classList.toggle(
                "sn-sidebar-visible"
            );

        });

        document.addEventListener("click", function (event) {

            const clickedInsideSidebar =
                sidebar.contains(event.target);

            const clickedMenuButton =
                menuButton.contains(event.target);

            if (
                !clickedInsideSidebar &&
                !clickedMenuButton
            ) {
                sidebar.classList.remove(
                    "sn-sidebar-visible"
                );
            }

        });

    }

});