(function () {
    "use strict";

    document.addEventListener("DOMContentLoaded", function () {
        const panel = document.getElementById("noyaNotifPanel");
        const backdrop = document.getElementById("noyaNotifBackdrop");

        if (!panel || !backdrop) return;

        const closeBtn = document.getElementById("noyaNotifCloseBtn");
        const refreshBtn = document.getElementById("noyaNotifRefreshBtn");
        const retryBtn = document.getElementById("noyaNotifRetryBtn");
        const markAllBtn = document.getElementById("noyaNotifMarkAllBtn");
        const clearReadBtn = document.getElementById("noyaNotifClearReadBtn");

        const loadingEl = document.getElementById("noyaNotifLoading");
        const errorEl = document.getElementById("noyaNotifError");
        const errorMessageEl = document.getElementById("noyaNotifErrorMessage");
        const emptyEl = document.getElementById("noyaNotifEmpty");
        const emptyTitleEl = document.getElementById("noyaNotifEmptyTitle");
        const emptyTextEl = document.getElementById("noyaNotifEmptyText");
        const listEl = document.getElementById("noyaNotifList");

        const unreadPill = document.getElementById("noyaNotifPanelUnreadPill");
        const tabUnreadCount = document.getElementById("noyaNotifTabUnreadCount");
        const tabs = panel.querySelectorAll("[data-notif-filter]");
        const triggers = document.querySelectorAll("[data-open-notification-panel]");
        const badges = document.querySelectorAll("[data-notif-unread-badge]");

        const antiForgeryInput = document.querySelector(
            "#noyaNotifAntiForgery input[name='__RequestVerificationToken']"
        );
        const antiForgeryToken = antiForgeryInput ? antiForgeryInput.value : "";

        let isOpen = false;
        let activeFilter = "all";
        let currentNotifications = [];
        let lastUnreadCount = null;
        let lastFocusedTrigger = null;
        let toastTimer = null;
        let isBusy = false;
        let hideBackdropTimer = null;

        const PANEL_BASE = "/notifications";
        const POLL_INTERVAL_MS = 15000;

        // =========================================
        // HELPERS
        // =========================================

        function formatBadgeCount(count) {
            return count > 99 ? "99+" : String(count);
        }

        function updateUnreadBadges(count) {
            const safeCount = Math.max(0, Number(count) || 0);
            const label = formatBadgeCount(safeCount);

            badges.forEach(function (badge) {
                badge.textContent = label;
                badge.hidden = safeCount <= 0;
            });

            if (unreadPill) {
                unreadPill.textContent = label;
                unreadPill.hidden = safeCount <= 0;
            }

            if (tabUnreadCount) {
                tabUnreadCount.textContent = label;
                tabUnreadCount.hidden = safeCount <= 0;
            }

            if (markAllBtn) {
                markAllBtn.disabled = safeCount <= 0;
            }
        }

        function getSafeActionUrl(url) {
            if (typeof url !== "string") return null;
            const trimmed = url.trim();
            if (!trimmed || !/^\/(?!\/)/.test(trimmed) || trimmed.includes("\\")) return null;
            return trimmed;
        }

        function getPanelCardHref(item, safeUrl) {
            if (!safeUrl) return null;
            return item.isRead
                ? safeUrl
                : PANEL_BASE + "?handler=Open&id=" + encodeURIComponent(item.id);
        }

        function getTypeMeta(type) {
            const key = String(type || "").trim().toLowerCase();
            switch (key) {
                case "order":
                    return { cls: "type-order", icon: "fa-box" };
                case "shipping":
                    return { cls: "type-shipping", icon: "fa-truck" };
                case "support":
                    return { cls: "type-support", icon: "fa-headset" };
                case "inventory":
                    return { cls: "type-inventory", icon: "fa-triangle-exclamation" };
                default:
                    return { cls: "type-default", icon: "fa-bell" };
            }
        }

        function parseUtcDate(value) {
            if (!value) return null;
            const raw = String(value);
            const normalized = /(?:Z|[+-]\d{2}:\d{2})$/i.test(raw) ? raw : raw + "Z";
            const parsed = new Date(normalized);
            return Number.isNaN(parsed.getTime()) ? null : parsed;
        }

        function formatRelativeTime(date) {
            if (!date) return "";
            const diffSeconds = Math.floor((Date.now() - date.getTime()) / 1000);
            if (diffSeconds < 60) return "Just now";
            const diffMinutes = Math.floor(diffSeconds / 60);
            if (diffMinutes < 60) return diffMinutes + "m ago";
            const diffHours = Math.floor(diffMinutes / 60);
            if (diffHours < 24) return diffHours + "h ago";
            const diffDays = Math.floor(diffHours / 24);
            if (diffDays < 7) return diffDays + "d ago";
            return date.toLocaleDateString(undefined, {
                month: "short",
                day: "numeric",
                year: date.getFullYear() === new Date().getFullYear() ? undefined : "numeric"
            });
        }

        function setViewState(state, message) {
            if (loadingEl) loadingEl.hidden = state !== "loading";
            if (errorEl) errorEl.hidden = state !== "error";
            if (emptyEl) emptyEl.hidden = state !== "empty";
            if (listEl) listEl.hidden = state !== "list";

            if (state === "error" && errorMessageEl) {
                errorMessageEl.textContent = message || "Unable to load notifications.";
            }

            if (state === "empty") {
                if (activeFilter === "unread") {
                    if (emptyTitleEl) emptyTitleEl.textContent = "No unread notifications";
                    if (emptyTextEl) emptyTextEl.textContent = "You have read every recent store alert.";
                } else {
                    if (emptyTitleEl) emptyTitleEl.textContent = "You're all caught up!";
                    if (emptyTextEl) emptyTextEl.textContent = "New orders, inventory alerts, and customer updates will appear here.";
                }
            }
        }

        function setTriggersExpanded(expanded) {
            triggers.forEach(function (trigger) {
                trigger.setAttribute("aria-expanded", String(expanded));
            });
        }

        // =========================================
        // RENDER
        // =========================================

        function renderNotifications(items) {
            if (!listEl) return;
            listEl.replaceChildren();

            if (!Array.isArray(items) || items.length === 0) {
                setViewState("empty");
                return;
            }

            const fragment = document.createDocumentFragment();

            items.forEach(function (item) {
                const isRead = Boolean(item.isRead);
                const meta = getTypeMeta(item.type);
                const createdDate = parseUtcDate(item.createdAtUtc);
                const safeUrl = getSafeActionUrl(item.actionUrl);
                const cardHref = getPanelCardHref(item, safeUrl);
                const isActionable = Boolean(cardHref);

                const card = document.createElement("article");
                card.className = "noya-notif-card " +
                    (isRead ? "is-read" : "is-unread") +
                    (isActionable ? " is-actionable" : "");
                card.dataset.id = String(item.id);
                if (isActionable) {
                    card.dataset.href = cardHref;
                    card.tabIndex = 0;
                    card.setAttribute("role", "link");
                    card.addEventListener("click", function (event) {
                        if (event.target.closest("a, button, form, input")) return;
                        window.location.href = cardHref;
                    });
                    card.addEventListener("keydown", function (event) {
                        if (event.target !== card) return;
                        if (event.key === "Enter" || event.key === " ") {
                            event.preventDefault();
                            window.location.href = cardHref;
                        }
                    });
                }

                // Icon
                const iconWrap = document.createElement("div");
                iconWrap.className = "noya-notif-card-icon " + meta.cls;
                iconWrap.setAttribute("aria-hidden", "true");
                const iconEl = document.createElement("i");
                iconEl.className = "fa-solid " + meta.icon;
                iconWrap.appendChild(iconEl);

                // Content
                const content = document.createElement("div");
                content.className = "noya-notif-card-content";

                const top = document.createElement("div");
                top.className = "noya-notif-card-top";

                const title = document.createElement("h3");
                title.className = "noya-notif-card-title";
                if (isActionable) {
                    const titleLink = document.createElement("a");
                    titleLink.className = "noya-notif-card-title-link";
                    titleLink.href = cardHref;
                    titleLink.textContent = item.title || "Notification";
                    title.appendChild(titleLink);
                } else {
                    title.textContent = item.title || "Notification";
                }
                top.appendChild(title);

                if (!isRead) {
                    const dot = document.createElement("span");
                    dot.className = "noya-notif-dot";
                    dot.title = "Unread";
                    top.appendChild(dot);
                }

                const message = document.createElement("p");
                message.className = "noya-notif-card-msg";
                message.textContent = item.message || "";

                const footer = document.createElement("div");
                footer.className = "noya-notif-card-footer";

                const metaWrap = document.createElement("div");
                metaWrap.className = "noya-notif-card-meta";

                if (createdDate) {
                    const time = document.createElement("span");
                    time.className = "noya-notif-time";
                    time.textContent = formatRelativeTime(createdDate);
                    time.title = createdDate.toLocaleString();
                    metaWrap.appendChild(time);
                }

                if (item.type) {
                    const typeTag = document.createElement("span");
                    typeTag.className = "noya-notif-type-tag";
                    typeTag.textContent = item.type;
                    metaWrap.appendChild(typeTag);
                }

                const actions = document.createElement("div");
                actions.className = "noya-notif-card-actions";

                if (cardHref) {
                    const linkBtn = document.createElement("a");
                    linkBtn.className = "noya-notif-mini-btn is-link-btn";
                    linkBtn.href = cardHref;
                    linkBtn.title = "Open details";
                    linkBtn.setAttribute("aria-label", "Open details");
                    const linkIcon = document.createElement("i");
                    linkIcon.className = "fa-solid fa-arrow-up-right-from-square";
                    linkBtn.appendChild(linkIcon);
                    actions.appendChild(linkBtn);
                }

                if (!isRead) {
                    const readBtn = document.createElement("button");
                    readBtn.type = "button";
                    readBtn.className = "noya-notif-mini-btn is-read-btn";
                    readBtn.title = "Mark as read";
                    readBtn.setAttribute("aria-label", "Mark as read");
                    readBtn.addEventListener("click", function (event) {
                        event.stopPropagation();
                        markAsRead(item.id);
                    });
                    const readIcon = document.createElement("i");
                    readIcon.className = "fa-solid fa-check";
                    readBtn.appendChild(readIcon);
                    actions.appendChild(readBtn);
                }

                const deleteBtn = document.createElement("button");
                deleteBtn.type = "button";
                deleteBtn.className = "noya-notif-mini-btn is-delete-btn";
                deleteBtn.title = "Delete notification";
                deleteBtn.setAttribute("aria-label", "Delete notification");
                deleteBtn.addEventListener("click", function (event) {
                    event.stopPropagation();
                    deleteNotification(item.id);
                });
                const deleteIcon = document.createElement("i");
                deleteIcon.className = "fa-regular fa-trash-can";
                deleteBtn.appendChild(deleteIcon);
                actions.appendChild(deleteBtn);

                footer.appendChild(metaWrap);
                footer.appendChild(actions);

                content.appendChild(top);
                content.appendChild(message);
                content.appendChild(footer);

                card.appendChild(iconWrap);
                card.appendChild(content);

                fragment.appendChild(card);
            });

            listEl.appendChild(fragment);
            setViewState("list");
        }

        // =========================================
        // API CALLS
        // =========================================

        async function fetchPanel(showSkeleton) {
            if (showSkeleton) {
                setViewState("loading");
            }
            if (refreshBtn) {
                refreshBtn.classList.add("is-spinning");
            }

            try {
                const unreadOnly = activeFilter === "unread";
                const url = PANEL_BASE + "?handler=Panel&unreadOnly=" + unreadOnly + "&pageSize=25";
                const response = await fetch(url, {
                    method: "GET",
                    credentials: "same-origin",
                    cache: "no-store",
                    headers: { "Accept": "application/json" }
                });

                if (!response.ok) {
                    throw new Error("Unable to load notifications.");
                }

                const data = await response.json();
                const unreadCount = Math.max(0, Number(data.unreadCount) || 0);
                currentNotifications = Array.isArray(data.notifications) ? data.notifications : [];
                lastUnreadCount = unreadCount;

                updateUnreadBadges(unreadCount);
                renderNotifications(currentNotifications);
            } catch (err) {
                setViewState("error", err && err.message ? err.message : "Unable to load notifications.");
            } finally {
                if (refreshBtn) {
                    refreshBtn.classList.remove("is-spinning");
                }
            }
        }

        async function postAction(url) {
            const headers = {
                "Accept": "application/json"
            };
            if (antiForgeryToken) {
                headers["RequestVerificationToken"] = antiForgeryToken;
            }

            const response = await fetch(url, {
                method: "POST",
                credentials: "same-origin",
                headers: headers
            });

            if (!response.ok) {
                throw new Error("Action failed. Please try again.");
            }

            return response.json();
        }

        async function markAsRead(id) {
            if (isBusy) return;
            isBusy = true;
            try {
                const data = await postAction(
                    PANEL_BASE + "?handler=ReadJson&id=" + encodeURIComponent(id)
                );
                const unreadCount = Math.max(0, Number(data.unreadCount) || 0);
                lastUnreadCount = unreadCount;
                updateUnreadBadges(unreadCount);

                if (activeFilter === "unread") {
                    currentNotifications = currentNotifications.filter(function (item) {
                        return item.id !== id;
                    });
                } else {
                    currentNotifications = currentNotifications.map(function (item) {
                        return item.id === id ? Object.assign({}, item, { isRead: true }) : item;
                    });
                }

                renderNotifications(currentNotifications);
            } catch (err) {
                setViewState("error", err.message);
            } finally {
                isBusy = false;
            }
        }

        async function markAllAsRead() {
            if (isBusy) return;
            isBusy = true;
            try {
                await postAction(PANEL_BASE + "?handler=ReadAllJson");
                lastUnreadCount = 0;
                updateUnreadBadges(0);

                if (activeFilter === "unread") {
                    currentNotifications = [];
                } else {
                    currentNotifications = currentNotifications.map(function (item) {
                        return Object.assign({}, item, { isRead: true });
                    });
                }

                renderNotifications(currentNotifications);
            } catch (err) {
                setViewState("error", err.message);
            } finally {
                isBusy = false;
            }
        }

        async function deleteNotification(id) {
            if (isBusy) return;
            isBusy = true;
            try {
                const data = await postAction(
                    PANEL_BASE + "?handler=DeleteJson&id=" + encodeURIComponent(id)
                );
                const unreadCount = Math.max(0, Number(data.unreadCount) || 0);
                lastUnreadCount = unreadCount;
                updateUnreadBadges(unreadCount);

                currentNotifications = currentNotifications.filter(function (item) {
                    return item.id !== id;
                });
                renderNotifications(currentNotifications);
            } catch (err) {
                setViewState("error", err.message);
            } finally {
                isBusy = false;
            }
        }

        async function clearReadNotifications() {
            if (isBusy) return;
            isBusy = true;
            try {
                const data = await postAction(PANEL_BASE + "?handler=DeleteReadJson");
                const unreadCount = Math.max(0, Number(data.unreadCount) || 0);
                lastUnreadCount = unreadCount;
                updateUnreadBadges(unreadCount);

                currentNotifications = currentNotifications.filter(function (item) {
                    return !item.isRead;
                });
                renderNotifications(currentNotifications);
            } catch (err) {
                setViewState("error", err.message);
            } finally {
                isBusy = false;
            }
        }

        // =========================================
        // TOAST
        // =========================================

        function showNotificationToast(newCount) {
            let toast = document.getElementById("noyaNotifToast");

            if (!toast) {
                toast = document.createElement("div");
                toast.id = "noyaNotifToast";
                toast.className = "noya-notif-toast";
                toast.setAttribute("role", "status");

                const iconWrap = document.createElement("div");
                iconWrap.className = "noya-notif-toast-icon";
                const icon = document.createElement("i");
                icon.className = "fa-regular fa-bell";
                iconWrap.appendChild(icon);

                const body = document.createElement("div");
                body.className = "noya-notif-toast-body";
                const title = document.createElement("strong");
                title.textContent = "New Notification";
                const msg = document.createElement("span");
                msg.id = "noyaNotifToastMessage";
                body.appendChild(title);
                body.appendChild(msg);

                const close = document.createElement("button");
                close.type = "button";
                close.className = "noya-notif-toast-close";
                close.setAttribute("aria-label", "Dismiss notification");
                close.textContent = "\u00d7";
                close.addEventListener("click", function (event) {
                    event.stopPropagation();
                    toast.classList.remove("is-visible");
                });

                toast.appendChild(iconWrap);
                toast.appendChild(body);
                toast.appendChild(close);

                toast.addEventListener("click", function () {
                    toast.classList.remove("is-visible");
                    openPanel(null);
                });

                document.body.appendChild(toast);
            }

            const msgEl = document.getElementById("noyaNotifToastMessage");
            if (msgEl) {
                msgEl.textContent =
                    "You have " + newCount + " unread notification" + (newCount === 1 ? "" : "s") + ". Click to view.";
            }

            toast.classList.add("is-visible");
            clearTimeout(toastTimer);
            toastTimer = setTimeout(function () {
                toast.classList.remove("is-visible");
            }, 5000);
        }

        // =========================================
        // POLLING
        // =========================================

        async function pollUnreadCount() {
            if (document.hidden) return;

            try {
                const response = await fetch(PANEL_BASE + "?handler=UnreadCount", {
                    method: "GET",
                    credentials: "same-origin",
                    cache: "no-store",
                    headers: { "Accept": "application/json" }
                });

                if (!response.ok) return;

                const data = await response.json();
                const unread = Math.max(0, Number(data.unreadCount) || 0);

                updateUnreadBadges(unread);

                if (lastUnreadCount !== null && unread > lastUnreadCount) {
                    if (isOpen) {
                        fetchPanel(false);
                    } else {
                        showNotificationToast(unread);
                    }
                }

                lastUnreadCount = unread;
            } catch (err) {
                // Silent failure on background poll
            }
        }

        // =========================================
        // OPEN / CLOSE
        // =========================================

        function openPanel(trigger) {
            if (isOpen) return;
            isOpen = true;
            lastFocusedTrigger = trigger || document.activeElement;

            clearTimeout(hideBackdropTimer);
            backdrop.hidden = false;
            backdrop.setAttribute("aria-hidden", "false");
            panel.setAttribute("aria-hidden", "false");
            document.body.classList.add("noya-notif-panel-open");
            setTriggersExpanded(true);

            requestAnimationFrame(function () {
                backdrop.classList.add("is-open");
                panel.classList.add("is-open");
                panel.focus();
            });

            fetchPanel(true);
        }

        function closePanel() {
            if (!isOpen) return;
            isOpen = false;

            backdrop.classList.remove("is-open");
            panel.classList.remove("is-open");
            panel.setAttribute("aria-hidden", "true");
            backdrop.setAttribute("aria-hidden", "true");
            document.body.classList.remove("noya-notif-panel-open");
            setTriggersExpanded(false);

            hideBackdropTimer = setTimeout(function () {
                if (!isOpen) {
                    backdrop.hidden = true;
                }
            }, 240);

            if (lastFocusedTrigger && typeof lastFocusedTrigger.focus === "function") {
                lastFocusedTrigger.focus();
            }
        }

        // =========================================
        // EVENT BINDINGS
        // =========================================

        triggers.forEach(function (trigger) {
            trigger.addEventListener("click", function (event) {
                event.preventDefault();
                if (isOpen) {
                    closePanel();
                } else {
                    openPanel(trigger);
                }
            });
        });

        if (closeBtn) closeBtn.addEventListener("click", closePanel);
        backdrop.addEventListener("click", closePanel);

        if (refreshBtn) {
            refreshBtn.addEventListener("click", function () {
                fetchPanel(false);
            });
        }

        if (retryBtn) {
            retryBtn.addEventListener("click", function () {
                fetchPanel(true);
            });
        }

        if (markAllBtn) {
            markAllBtn.addEventListener("click", markAllAsRead);
        }

        if (clearReadBtn) {
            clearReadBtn.addEventListener("click", clearReadNotifications);
        }

        tabs.forEach(function (tab) {
            tab.addEventListener("click", function () {
                const filter = tab.dataset.notifFilter || "all";
                if (filter === activeFilter) return;

                activeFilter = filter;
                tabs.forEach(function (t) {
                    const active = t === tab;
                    t.classList.toggle("is-active", active);
                    t.setAttribute("aria-selected", String(active));
                });

                fetchPanel(true);
            });
        });

        document.addEventListener("keydown", function (event) {
            if (event.key === "Escape" && isOpen) {
                closePanel();
            }
        });

        document.addEventListener("visibilitychange", function () {
            if (!document.hidden) {
                pollUnreadCount();
            }
        });

        // Initial badge sync & periodic polling
        pollUnreadCount();
        setInterval(pollUnreadCount, POLL_INTERVAL_MS);
    });
})();
