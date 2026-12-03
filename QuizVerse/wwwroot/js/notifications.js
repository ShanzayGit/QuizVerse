$(function () {
    // Only runs when the bell exists, which means a user is logged in
    if (typeof signalR === "undefined" || $("#bellCount").length === 0) return;

    var connection = new signalR.HubConnectionBuilder()
        .withUrl("/hubs/notifications")
        .withAutomaticReconnect()
        .build();

    connection.on("ReceiveNotification", function (message, url) {
        // 1. Bump the bell counter
        var badge = $("#bellCount");
        badge.text((parseInt(badge.text()) || 0) + 1).removeClass("d-none");

        // 2. Show a toast. .text() keeps the message from running as HTML.
        var toast = $(
            '<div class="toast align-items-center border-0 show" role="alert">' +
            '<div class="d-flex"><div class="toast-body"></div>' +
            '<button type="button" class="btn-close me-2 m-auto" data-bs-dismiss="toast"></button>' +
            '</div></div>');

        var body = toast.find(".toast-body");
        if (url) body.append($("<a>").attr("href", url).text(message));
        else body.text(message);

        $("#toastArea").append(toast);
        setTimeout(function () { toast.remove(); }, 8000);
    });

    connection.start().catch(function (err) { console.error(err.toString()); });
});