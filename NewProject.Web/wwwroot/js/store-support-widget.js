
document.addEventListener("DOMContentLoaded", () => {
    const toggle = document.getElementById("noyaChatToggle");
    const panel = document.getElementById("noyaChatPanel");
    const close = document.getElementById("noyaChatClose");
    const badge = document.getElementById("noyaChatBadge");

    const messages = document.getElementById("noyaChatMessages");
    const form = document.getElementById("noyaSupportForm");
    const input = document.getElementById("noyaSupportMessage");
    const send = document.getElementById("noyaSupportSend");
    const status = document.getElementById("noyaSupportStatus");

    if (!toggle || !panel || !form) return;

    const baseUrl = "/SupportWidget";
    let opened = false;
    let busy = false;

    function updateBadge(count) {
        count = Number(count) || 0;
        badge.textContent = count > 99 ? "99+" : count;
        badge.hidden = count <= 0;
    }

    function createMessage(item) {
        const isAdmin = item.senderRole === "Admin";

        const row = document.createElement("div");
        row.className = isAdmin
            ? "noya-chat-message admin"
            : "noya-chat-message customer";

        const bubble = document.createElement("div");
        bubble.className = "noya-chat-bubble";

        const sender = document.createElement("strong");
        sender.textContent = isAdmin ? "NOYA Support" : "You";

        const text = document.createElement("p");
        text.textContent = item.content || "";

        const time = document.createElement("small");
        time.textContent = new Date(
            item.sentAtUtc
        ).toLocaleString();

        bubble.append(sender, text, time);
        row.appendChild(bubble);

        return row;
    }

    async function loadMessages() {
        try {
            const response = await fetch(
                `${baseUrl}?handler=Messages`,
                { credentials: "same-origin" }
            );

            if (response.status === 401) {
                messages.textContent =
                    "Please sign in to contact NOYA Support.";
                form.hidden = true;
                return;
            }

            const data = await response.json().catch(() => ({}));

            if (!response.ok)
                throw new Error(data.message || "Unable to load conversation.");

            messages.replaceChildren();

            if (!data.messages || data.messages.length === 0) {
                const empty = document.createElement("div");
                empty.className = "noya-chat-empty";
                empty.textContent =
                    "Start a conversation with our support team.";
                messages.appendChild(empty);
            } else {
                data.messages.forEach(item => {
                    messages.appendChild(createMessage(item));
                });
            }

            messages.scrollTop = messages.scrollHeight;
            status.textContent = "";

            updateBadge(0);

        } catch (error) {
            console.error(error);
            status.textContent = error.message;
        }
    }

    async function loadUnread() {
        try {
            const response = await fetch(
                `${baseUrl}?handler=Unread`,
                { credentials: "same-origin" }
            );

            const data = await response.json().catch(() => ({}));

            if (!response.ok)
                throw new Error(data.message || "Unable to update support notifications.");

            updateBadge(data.count);

        } catch (error) {
            console.error(error);
            status.textContent = error.message;
        }
    }

    async function openWidget() {
        panel.hidden = false;
        toggle.setAttribute("aria-expanded", "true");
        opened = true;

        await loadMessages();
    }

    function closeWidget() {
        panel.hidden = true;
        toggle.setAttribute("aria-expanded", "false");
        opened = false;
    }

    toggle.addEventListener("click", () => {
        opened ? closeWidget() : openWidget();
    });

    close.addEventListener("click", closeWidget);

    form.addEventListener("submit", async event => {
        event.preventDefault();

        if (busy) return;

        const content = input.value.trim();

        if (!content) return;

        busy = true;
        send.disabled = true;
        status.textContent = "Sending...";

        try {
            const response = await fetch(
                `${baseUrl}?handler=Send`,
                {
                    method: "POST",
                    credentials: "same-origin",
                    headers: {
                        "Content-Type": "application/json"
                    },
                    body: JSON.stringify({ content })
                }
            );

            const result = await response.json().catch(() => ({}));

            if (!response.ok)
                throw new Error(
                    result.message || "Unable to send message."
                );

            input.value = "";
            status.textContent = "Message sent.";

            await loadMessages();

        } catch (error) {
            status.textContent = error.message;
        } finally {
            busy = false;
            send.disabled = false;
            input.focus();
        }
    });

    loadUnread();

    setInterval(() => {
        if (opened) loadMessages();
        else loadUnread();
    }, 5000);
});
