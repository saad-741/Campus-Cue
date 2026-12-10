(() => {
    const widget = document.getElementById("notificationWidget");
    if (!widget) return;

    const bell = document.getElementById("notificationBell");
    const status = document.getElementById("notificationStatus");
    const count = document.getElementById("notificationCount");
    const list = document.getElementById("notificationList");
    const empty = document.getElementById("notificationEmpty");
    const messages = document.getElementById("notificationMessages");
    const token = document.querySelector('input[name="__RequestVerificationToken"]')?.value;
    let notifications = [];

    const safeUrl = url => typeof url === "string" && url.startsWith("/") && !url.startsWith("//");
    const render = () => {
        const unread = notifications.filter(notification => !notification.isRead).length;
        count.textContent = unread > 99 ? "99+" : String(unread);
        count.hidden = unread === 0;
        bell.setAttribute("aria-label", unread ? `Open notifications, ${unread} unread` : "Open notifications");
        list.replaceChildren();
        empty.hidden = notifications.length > 0;

        notifications.forEach(notification => {
            const row = document.createElement("div");
            row.className = `border-bottom px-3 py-3${notification.isRead ? "" : " bg-light"}`;
            const content = document.createElement("button");
            content.type = "button";
            content.className = "d-block w-100 text-start text-decoration-none text-body border-0 bg-transparent p-0";
            const message = document.createElement("span");
            message.className = "d-block small";
            message.textContent = notification.message;
            const date = document.createElement("span");
            date.className = "d-block small text-secondary mt-1";
            const createdAt = new Date(notification.createdAtUtc);
            date.textContent = Number.isNaN(createdAt.getTime()) ? "Just now" : createdAt.toLocaleString();
            content.append(message, date);
            content.addEventListener("click", async () => {
                await markRead(notification);
                if (safeUrl(notification.url)) window.location.assign(notification.url);
            });
            row.append(content);
            list.append(row);
        });
    };

    const post = async (url, body) => {
        const response = await fetch(url, {
            method: "POST",
            credentials: "same-origin",
            headers: {
                "Content-Type": "application/json",
                "RequestVerificationToken": token || ""
            },
            body: JSON.stringify(body || {})
        });
        if (!response.ok) throw new Error(`Notification request failed (${response.status}).`);
    };

    const markRead = async notification => {
        if (notification.isRead) return;
        notification.isRead = true;
        render();
        try {
            await post(widget.dataset.readUrl, { id: notification.id });
        } catch (error) {
            console.error("Unable to mark notification as read.", error);
        }
    };

    document.getElementById("markAllNotificationsRead").addEventListener("click", async () => {
        notifications.forEach(notification => { notification.isRead = true; });
        render();
        try {
            await post(widget.dataset.readAllUrl);
        } catch (error) {
            console.error("Unable to mark notifications as read.", error);
        }
    });

    const addNotification = payload => {
        const notification = typeof payload === "string"
            ? { id: crypto.randomUUID(), message: payload, createdAtUtc: new Date().toISOString(), isRead: false }
            : { ...payload, isRead: false };
        if (!notifications.some(item => item.id === notification.id)) {
            notifications.unshift(notification);
            notifications = notifications.slice(0, 50);
            render();
        }

        const toast = document.createElement("div");
        toast.className = "alert alert-info alert-dismissible fade show shadow";
        toast.setAttribute("role", "status");
        toast.append(document.createTextNode(notification.message));
        const close = document.createElement("button");
        close.type = "button";
        close.className = "btn-close";
        close.setAttribute("data-bs-dismiss", "alert");
        close.setAttribute("aria-label", "Close");
        toast.append(close);
        messages.append(toast);
        window.setTimeout(() => toast.remove(), 8000);
    };

    const setStatus = (state, message) => {
        bell.dataset.connectionState = state;
        bell.title = `Notifications: ${message.toLowerCase()}`;
        status.textContent = message;
    };

    render();
    fetch(widget.dataset.recentUrl, { credentials: "same-origin", headers: { Accept: "application/json" } })
        .then(response => {
            if (!response.ok) throw new Error(`Notification history failed (${response.status}).`);
            return response.json();
        })
        .then(items => {
            const receivedWhileLoading = notifications;
            notifications = items;
            receivedWhileLoading.forEach(item => {
                if (!notifications.some(saved => saved.id === item.id)) notifications.unshift(item);
            });
            render();
        })
        .catch(error => console.error("Unable to load notification history.", error));

    if (!window.signalR) {
        setStatus("unavailable", "Live connection unavailable; saved notifications remain available");
        console.error("SignalR client failed to load. Check the SignalR browser script request.");
        return;
    }

    const connection = new signalR.HubConnectionBuilder()
        .withUrl("/hubs/notifications")
        .withAutomaticReconnect()
        .build();

    connection.on("ReceiveNotification", addNotification);
    connection.onreconnecting(() => setStatus("reconnecting", "Reconnecting"));
    connection.onreconnected(() => setStatus("connected", "Connected"));
    connection.onclose(() => setStatus("disconnected", "Disconnected"));

    const connect = async () => {
        while (connection.state === signalR.HubConnectionState.Disconnected) {
            try {
                await connection.start();
                setStatus("connected", "Connected");
            } catch (error) {
                setStatus("reconnecting", "Reconnecting");
                console.warn("SignalR connection failed; retrying.", error);
                await new Promise(resolve => window.setTimeout(resolve, 3000));
            }
        }
    };
    connect();
})();
