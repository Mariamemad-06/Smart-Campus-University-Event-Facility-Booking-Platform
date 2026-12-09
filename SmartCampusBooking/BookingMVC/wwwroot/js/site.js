
// Notification Bell
document.addEventListener("DOMContentLoaded", function () {

    const badge = document.getElementById("notificationBadge");

    if (!badge)
        return;

    const countUrl = badge.dataset.countUrl;
    let previousCount = null;

    async function updateNotificationCount() {
        try {
            const response = await fetch(countUrl, {
                method: "GET",
                credentials: "same-origin"
            });

            if (!response.ok)
                return;

            const data = await response.json();
            const count = data.count ?? 0;

            if (count > 0) {
                badge.textContent = count > 99 ? "99+" : count;
                badge.classList.remove("d-none");
            } else {
                badge.textContent = "";
                badge.classList.add("d-none");
            }

            if (previousCount !== null && count > previousCount) {
                const bell = document.querySelector(".notification-bell-icon");

                if (bell) {
                    bell.classList.remove("ringing");
                    void bell.offsetWidth;
                    bell.classList.add("ringing");
                }
            }

            previousCount = count;
        }
        catch (error) {
            console.error("Failed to retrieve unread notifications:", error);
        }
    }

    updateNotificationCount();
    setInterval(updateNotificationCount, 15000);
});


// Campus Assistant Chatbot
document.addEventListener("DOMContentLoaded", function () {

    const toggleButton = document.getElementById("chatbot-toggle");
    const closeButton = document.getElementById("chatbot-close");
    const chatWindow = document.getElementById("chatbot-window");

    if (!toggleButton || !closeButton || !chatWindow)
        return;

    toggleButton.addEventListener("click", function () {
        chatWindow.classList.remove("d-none");
    });

    closeButton.addEventListener("click", function () {
        chatWindow.classList.add("d-none");
    });

    // Send chatbot messages
    const chatForm = document.getElementById("chatbot-form");
    const chatInput = document.getElementById("chatbot-input");
    const messagesContainer = document.getElementById("chatbot-messages");

    if (!chatForm || !chatInput || !messagesContainer)
        return;

    function addMessage(message, className) {
        const messageElement = document.createElement("div");
        messageElement.className = className;
        messageElement.textContent = message;

        messagesContainer.appendChild(messageElement);
        messagesContainer.scrollTop = messagesContainer.scrollHeight;
    }

    chatForm.addEventListener("submit", async function (event) {
        event.preventDefault();

        const message = chatInput.value.trim();

        if (!message)
            return;

        addMessage(message, "user-message");
        chatInput.value = "";

        const sendButton = chatForm.querySelector("button[type='submit']");
        sendButton.disabled = true;

        try {
            const response = await fetch("/Chatbot/Ask", {
                method: "POST",
                credentials: "same-origin",
                headers: {
                    "Content-Type": "application/json"
                },
                body: JSON.stringify({ message: message })
            });

            if (!response.ok)
                throw new Error("Chatbot request failed. Status: " + response.status);

            const data = await response.json();

            addMessage(data.reply, "bot-message");

            if (data.suggestions && Array.isArray(data.suggestions)) {
                data.suggestions.forEach(function (suggestion) {
                    addMessage(
                        suggestion.title + "\n" + suggestion.details,
                        "bot-message"
                    );
                });
            }
        }
        catch (error) {
            console.error("Chatbot error:", error);
            addMessage(
                "Sorry, something went wrong. Please try again.",
                "bot-message"
            );
        }
        finally {
            sendButton.disabled = false;
            chatInput.focus();
        }
    });
});
