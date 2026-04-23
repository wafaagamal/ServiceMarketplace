namespace Shared.Infrastructure.MessageBroker;

public class RabbitMQSettings
{
    public const string SectionName = "RabbitMQ";
    
    public string HostName { get; set; } = "localhost";
    public int Port { get; set; } = 5672;
    public string UserName { get; set; } = "guest";
    public string Password { get; set; } = "guest";
    public string VirtualHost { get; set; } = "/";
    public int RetryCount { get; set; } = 3;
    public int RetryDelayMs { get; set; } = 1000;
}

public static class RabbitMQExchanges
{
    public const string Orders = "orders.exchange";
    public const string Users = "users.exchange";
    public const string Notifications = "notifications.exchange";
}

public static class RabbitMQQueues
{
    // Order queues
    public const string OrderCreated = "orders.created.queue";
    public const string OrderStatusChanged = "orders.status.changed.queue";
    public const string OrderCompleted = "orders.completed.queue";
    public const string OrderCancelled = "orders.cancelled.queue";
    
    // User queues
    public const string UserCreated = "users.created.queue";
    public const string UserLocationUpdated = "users.location.updated.queue";
    
    // Notification queues
    public const string SendNotification = "notifications.send.queue";
    public const string RealTimeUpdate = "notifications.realtime.queue";
    
    // Rating queues
    public const string RatingCreated = "ratings.created.queue";
}

public static class RabbitMQRoutingKeys
{
    // Order routing keys
    public const string OrderCreated = "order.created";
    public const string OrderAccepted = "order.accepted";
    public const string OrderStatusChanged = "order.status.changed";
    public const string OrderCompleted = "order.completed";
    public const string OrderCancelled = "order.cancelled";
    
    // User routing keys
    public const string UserCreated = "user.created";
    public const string UserUpdated = "user.updated";
    public const string UserLocationUpdated = "user.location.updated";
    
    // Notification routing keys
    public const string NotificationSend = "notification.send";
    
    // Rating routing keys
    public const string RatingCreated = "rating.created";
    
    // Real-time routing keys
    public const string ProviderLocationBroadcast = "provider.location.broadcast";
}
