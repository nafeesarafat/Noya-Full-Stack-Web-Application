
document.addEventListener("DOMContentLoaded", () => {
    const root = document.getElementById("noyaAdminMessenger");
    if (!root) return;

    const list = document.getElementById("noyaConversationList");
    const search = document.getElementById("noyaConversationSearch");
    const messages = document.getElementById("noyaAdminMessages");
    const form = document.getElementById("noyaAdminReplyForm");
    const input = document.getElementById("noyaAdminReply");
    const send = document.getElementById("noyaAdminSend");
    const deleteConversation = document.getElementById("noyaDeleteConversation");
    const placeholder = document.getElementById("noyaAdminPlaceholder");
    const active = document.getElementById("noyaActiveConversation");
    const statusText = document.getElementById("noyaAdminReplyStatus");

    let conversations = [];
    let activeId = null;
    let currentFilter = "All";
    let searchText = "";

    const pageUrl = "/admin/support";

    function avatarUrl(path) {
        if (!path) return null;
        if (/^https?:\/\//i.test(path)) return path;

        const apiBase = document.getElementById(
            "noyaAdminMessenger"
        ).dataset.apiBase || "";

        return apiBase.replace(/\/$/, "") + "/" +
            path.replace(/^\//, "");
    }

    function createAvatar(name, image) {
        const avatar = document.createElement("div");
        avatar.className = "noya-conversation-avatar";

        if (image) {
            const img = document.createElement("img");
            img.src = avatarUrl(image);
            img.alt = name;
            img.onerror = () => {
                img.remove();
                avatar.textContent = (name || "N").charAt(0).toUpperCase();
            };
            avatar.appendChild(img);
        } else {
            avatar.textContent = (name || "N").charAt(0).toUpperCase();
        }

        return avatar;
    }

    function escapeText(value) {
        return String(value ?? "");
    }

    function renderList() {
        list.replaceChildren();

        const filtered = conversations.filter(item => {
            const matchesSearch =
                `${item.customerName} ${item.customerEmail} ${item.lastMessage}`
                    .toLowerCase().includes(searchText);

            const matchesFilter =
                currentFilter === "All" ||
                (currentFilter === "Unread" && item.unreadCount > 0) ||
                (currentFilter === "Replied" && item.status === "Replied");

            return matchesSearch && matchesFilter;
        });

        if (!filtered.length) {
            const empty = document.createElement("div");
            empty.className = "noya-list-empty";
            empty.textContent = "No conversations found.";
            list.appendChild(empty);
            return;
        }

        filtered.forEach(item => {
            const button = document.createElement("button");
            button.type = "button";
            button.className = "noya-conversation-item";

            if (item.unreadCount > 0) button.classList.add("unread");
            if (item.id === activeId) button.classList.add("selected");

            const avatar = createAvatar(
                item.customerName,
                item.customerAvatar
            );

            const info = document.createElement("div");
            info.className = "noya-conversation-info";

            const top = document.createElement("div");
            top.className = "noya-conversation-name";

            const name = document.createElement("strong");
            name.textContent = escapeText(item.customerName);

            top.appendChild(name);

            if (item.unreadCount > 0) {
                const unread = document.createElement("span");
                unread.className = "noya-unread-dot";
                top.appendChild(unread);
            }

            const email = document.createElement("small");
            email.className = "noya-conversation-email";
            email.textContent = escapeText(item.customerEmail);

            const preview = document.createElement("p");
            preview.textContent =
                (item.lastSenderRole === "Admin" ? "You: " : "") +
                escapeText(item.lastMessage || "New conversation");

            const meta = document.createElement("div");
            meta.className = "noya-conversation-meta";

            const time = document.createElement("small");
            time.textContent = new Date(
                item.updatedAtUtc
            ).toLocaleString();

            const conversationStatus = document.createElement("span");
            conversationStatus.className = "noya-conversation-status";
            conversationStatus.textContent = escapeText(item.status);

            meta.append(time, conversationStatus);
            info.append(top, email, preview, meta);
            button.append(avatar, info);

            button.addEventListener("click", () => {
                openConversation(item.id);
            });

            list.appendChild(button);
        });
    }

    function renderMessages(data) {
        messages.replaceChildren();

        (data.messages || []).forEach(item => {
            const admin = item.senderRole === "Admin";

            const row = document.createElement("div");
            row.className = admin
                ? "noya-message-row admin"
                : "noya-message-row customer";

            const bubble = document.createElement("div");
            bubble.className = "noya-message-bubble";

            const sender = document.createElement("strong");
            sender.textContent = admin ? "You" : data.customerName;

            const content = document.createElement("p");
            content.textContent = escapeText(item.content);

            const time = document.createElement("small");
            time.textContent = new Date(
                item.sentAtUtc
            ).toLocaleString();

            bubble.append(sender, content, time);
            row.appendChild(bubble);
            messages.appendChild(row);
        });

        messages.scrollTop = messages.scrollHeight;
    }


    async function loadInbox() {
        try {
            const response = await fetch(
                `${pageUrl}?handler=Inbox`,
                {
                    credentials: "same-origin",
                    headers: {
                        "Accept": "application/json"
                    }
                }
            );

            const result = await response.json().catch(() => ({}));

            if (!response.ok) {
                throw new Error(
                    result.message ||
                    `Inbox request failed (${response.status}).`
                );
            }

            conversations = result.conversations || [];

            document.getElementById(
                "noyaInboxTotal"
            ).textContent = `${result.total ?? 0} conversations`;

            document.getElementById(
                "noyaUnreadTotal"
            ).textContent = `${result.unread ?? 0} unread`;

            renderList();

        } catch (error) {
            console.error("Support inbox error:", error);

            list.innerHTML = "";

            const errorElement = document.createElement("div");
            errorElement.className = "noya-list-empty";
            errorElement.textContent = error.message;

            list.appendChild(errorElement);
        }
    }


    async function openConversation(id) {
        activeId = id;

        placeholder.hidden = true;
        active.hidden = false;

        messages.textContent = "Loading conversation...";

        try {
            const response = await fetch(
                `${pageUrl}?handler=Conversation&id=${id}`,
                { credentials: "same-origin" }
            );

            if (!response.ok)
                throw new Error("Unable to open conversation.");

            const data = await response.json();

            if (activeId !== id) return;

            document.getElementById(
                "noyaActiveName"
            ).textContent = data.customerName;

            document.getElementById(
                "noyaActiveEmail"
            ).textContent = data.customerEmail;

            document.getElementById(
                "noyaActiveStatus"
            ).textContent = data.status;

            const avatarContainer = document.getElementById(
                "noyaActiveAvatar"
            );

            avatarContainer.replaceWith(
                Object.assign(
                    createAvatar(
                        data.customerName,
                        data.customerAvatar
                    ),
                    { id: "noyaActiveAvatar" }
                )
            );

            renderMessages(data);

            await loadInbox();
        } catch (error) {
            messages.textContent = error.message;
        }
    }

    deleteConversation.addEventListener("click", async () => {
        if (!activeId || !window.confirm(
            "Delete this conversation and all of its messages? This cannot be undone."
        )) return;

        const id = activeId;
        deleteConversation.disabled = true;
        statusText.textContent = "Deleting conversation...";

        try {
            const response = await fetch(
                `${pageUrl}?handler=Delete&id=${id}`,
                {
                    method: "POST",
                    credentials: "same-origin",
                    headers: { "Accept": "application/json" }
                }
            );

            const result = await response.json().catch(() => ({}));
            if (!response.ok)
                throw new Error(result.message || "Unable to delete conversation.");

            activeId = null;
            active.hidden = true;
            placeholder.hidden = false;
            statusText.textContent = "";
            await loadInbox();
        } catch (error) {
            statusText.textContent = error.message;
        } finally {
            deleteConversation.disabled = false;
        }
    });

    form.addEventListener("submit", async event => {
        event.preventDefault();

        const content = input.value.trim();

        if (!content || !activeId) return;

        send.disabled = true;
        statusText.textContent = "Sending...";

        try {
            const response = await fetch(
                `${pageUrl}?handler=Reply&id=${activeId}`,
                {
                    method: "POST",
                    credentials: "same-origin",
                    headers: {
                        "Content-Type": "application/json"
                    },
                    body: JSON.stringify({ content })
                }
            );

            const result = await response.json();

            if (!response.ok)
                throw new Error(
                    result.message || "Unable to send reply."
                );

            input.value = "";
            statusText.textContent = "Reply sent successfully.";

            await openConversation(activeId);
            await loadInbox();

        } catch (error) {
            statusText.textContent = error.message;
        } finally {
            send.disabled = false;
        }
    });

    search.addEventListener("input", () => {
        searchText = search.value.trim().toLowerCase();
        renderList();
    });

    document.querySelectorAll(
        ".noya-inbox-filters button"
    ).forEach(button => {
        button.addEventListener("click", () => {
            document.querySelectorAll(
                ".noya-inbox-filters button"
            ).forEach(x => x.classList.remove("active"));

            button.classList.add("active");
            currentFilter = button.dataset.filter;
            renderList();
        });
    });

    async function refreshActiveConversation() {
        if (!activeId) return;

        const id = activeId;
        await openConversation(id);
    }

    let pendingConversationId = (() => {
        const raw = new URLSearchParams(window.location.search).get("conversationId");
        const parsed = Number.parseInt(raw || "", 10);
        return Number.isInteger(parsed) && parsed > 0 ? parsed : null;
    })();

    async function initInbox() {
        await loadInbox();

        if (pendingConversationId) {
            const targetId = pendingConversationId;
            pendingConversationId = null;

            const exists = conversations.some(item => item.id === targetId);
            if (exists) {
                await openConversation(targetId);
            }
        }
    }

    initInbox();

    // Update incoming conversations.
    setInterval(loadInbox, 5000);

    // Update the currently open conversation.
    setInterval(refreshActiveConversation, 5000);
});
