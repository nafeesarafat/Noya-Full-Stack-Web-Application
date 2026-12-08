
document.addEventListener("DOMContentLoaded", function () {

    const toggle = document.getElementById("noyaChatToggle");
    const panel = document.getElementById("noyaChatPanel");
    const close = document.getElementById("noyaChatClose");

    const badge = document.getElementById("noyaChatBadge");
    const messages = document.getElementById("noyaChatMessages");

    const form = document.getElementById("noyaSupportForm");
    const status = document.getElementById("noyaSupportStatus");
    const sendButton = document.getElementById("noyaSupportSend");

    if (!toggle || !panel) return;

    let opened = false;

    const baseUrl = "/SupportWidget";

    function getHeaders() {
        const token = document.querySelector(
            'input[name="__RequestVerificationToken"]'
        )?.value;

        return {
            "Content-Type": "application/json",
            "RequestVerificationToken": token || ""
        };
    }

    function updateBadge(count) {

        count = Number(count) || 0;

        badge.textContent = count > 99 ? "99+" : count;

        badge.hidden = count <= 0;
    }

    async function loadUnreadCount() {

        try {

            const response = await fetch(
                `${baseUrl}?handler=Unread`,
                { credentials: "same-origin" }
            );

            if (!response.ok) return;

            const data = await response.json();

            updateBadge(data.count);

        }
        catch (error) {
            console.error("Support notification error:", error);
        }
    }

    function renderMessages(data) {

        messages.replaceChildren();

        if (!Array.isArray(data) || data.length === 0) {

            const empty = document.createElement("p");

            empty.className = "noya-chat-empty";

            empty.textContent =
                "You haven't submitted any support messages yet.";

            messages.appendChild(empty);

            return;
        }

        data.forEach(item => {

            const card = document.createElement("article");

            card.className = "noya-chat-ticket";

            const subject = document.createElement("strong");
            subject.textContent = item.subject || "Support request";

            const customerMessage = document.createElement("p");
            customerMessage.textContent = item.message || "";

            const statusText = document.createElement("small");
            statusText.textContent = `Status: ${item.status || "New"}`;

            card.append(subject, customerMessage, statusText);

            if (item.adminReply) {

                const reply = document.createElement("div");

                reply.className = "noya-chat-reply";

                const heading = document.createElement("strong");

                heading.textContent = "NOYA Support replied";

                const replyText = document.createElement("p");

                replyText.textContent = item.adminReply;

                reply.append(heading, replyText);

                card.appendChild(reply);
            }

            messages.appendChild(card);

        });
    }

    async function loadMessages() {

        messages.textContent = "Loading messages...";

        try {

            const response = await fetch(
                `${baseUrl}?handler=Messages`,
                { credentials: "same-origin" }
            );

            if (response.status === 401) {

                messages.textContent =
                    "Sign in to view your previous support conversations.";

                return;
            }

            if (!response.ok)
                throw new Error("Unable to load support messages.");

            const data = await response.json();

            renderMessages(data);

        }
        catch (error) {

            messages.textContent = error.message;

        }
    }

    async function markNotificationsRead() {

        try {

            const response = await fetch(
                `${baseUrl}?handler=Read`,
                {
                    method: "POST",
                    headers: getHeaders(),
                    credentials: "same-origin"
                }
            );

            if (response.ok) {
                updateBadge(0);
            }

        }
        catch (error) {

            console.error("Mark read error:", error);

        }
    }

    async function openWidget() {

        panel.hidden = false;

        opened = true;

        await loadMessages();

        await markNotificationsRead();

    }

    function closeWidget() {

        panel.hidden = true;

        opened = false;

    }

    toggle.addEventListener("click", async function () {

        if (opened) {
            closeWidget();
        }
        else {
            await openWidget();
        }

    });

    close.addEventListener("click", closeWidget);

    form.addEventListener("submit", async function (event) {

        event.preventDefault();

        const formData = new FormData(form);

        const payload = {
            name: formData.get("Name"),
            email: formData.get("Email"),
            subject: formData.get("Subject"),
            message: formData.get("Message")
        };

        sendButton.disabled = true;

        status.textContent = "Sending message...";

        try {

            const response = await fetch(
                `${baseUrl}?handler=Send`,
                {
                    method: "POST",
                    headers: getHeaders(),
                    credentials: "same-origin",
                    body: JSON.stringify(payload)
                }
            );

            const result = await response.json();

            if (!response.ok) {
                throw new Error(
                    result.message || "Unable to send your message."
                );
            }

            status.textContent = result.message;

            form.reset();

            await loadMessages();

        }
        catch (error) {

            status.textContent = error.message;

        }
        finally {

            sendButton.disabled = false;

        }

    });

    // Refresh notification count every 30 seconds.

    loadUnreadCount();

    setInterval(loadUnreadCount, 30000);

    if (window.lucide) {
        window.lucide.createIcons();
    }

});
