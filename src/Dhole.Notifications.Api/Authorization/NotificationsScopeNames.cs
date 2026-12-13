namespace Dhole.Notifications.Api.Authorization;

internal static class NotificationsScopeNames
{
    public const string HubTicketCreate = "dhole.notifications.hub.ticket.create";
    public const string HubNegotiate = "dhole.notifications.hub.negotiate";
    public const string HubConnect = "dhole.notifications.hub.connect";
    public const string HubSubscribe = "dhole.notifications.hub.subscribe-resource";
    public const string HubUnsubscribe = "dhole.notifications.hub.unsubscribe-resource";
    public const string InboxView = "dhole.notifications.inbox.view";
    public const string InboxUnreadCountView = "dhole.notifications.inbox.unread-count.view";
    public const string InboxMarkRead = "dhole.notifications.inbox.mark-read";
    public const string InboxMarkAllRead = "dhole.notifications.inbox.mark-all-read";
    public const string MessagesCreate = "dhole.notifications.messages.create";
    public const string MessagesView = "dhole.notifications.messages.view";
    public const string MessagesViewDetail = "dhole.notifications.messages.view-detail";
    public const string MessagesCancel = "dhole.notifications.messages.cancel";
    public const string HistoryEntityView = "dhole.notifications.history.entity.view";
    public const string HistoryRecipientView = "dhole.notifications.history.recipient.view";
    public const string TemplatesView = "dhole.notifications.templates.view";
    public const string TemplatesViewDetail = "dhole.notifications.templates.view-detail";
    public const string TemplatesCreate = "dhole.notifications.templates.create";
    public const string TemplatesEdit = "dhole.notifications.templates.edit";
    public const string TemplatesSetActive = "dhole.notifications.templates.set-active";
    public const string TemplatesDelete = "dhole.notifications.templates.delete";
    public const string TemplatesManage = "notifications.templates.manage";
    public const string HistoryView = "notifications.history.view";
    public const string UsersSendCredentials = "auth.users.send-credentials";
}
