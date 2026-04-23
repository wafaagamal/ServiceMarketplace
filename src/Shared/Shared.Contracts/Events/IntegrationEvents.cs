using Shared.Contracts.Enums;

namespace Shared.Contracts.Events;

// Base event interface
public interface IIntegrationEvent
{
    Guid EventId { get; }
    DateTime OccurredOn { get; }
    string EventType { get; }
}

// Base event class
public abstract record IntegrationEvent : IIntegrationEvent
{
    public Guid EventId { get; init; } = Guid.NewGuid();
    public DateTime OccurredOn { get; init; } = DateTime.UtcNow;
    public abstract string EventType { get; }
}

// User Events
public record UserCreatedEvent(
    string UserId,
    string Email,
    string FirstName,
    string LastName,
    UserType UserType
) : IntegrationEvent
{
    public override string EventType => "user.created";
}

public record UserUpdatedEvent(
    string UserId,
    string? FirstName,
    string? LastName,
    bool? IsActive
) : IntegrationEvent
{
    public override string EventType => "user.updated";
}

public record UserLocationUpdatedEvent(
    string UserId,
    double Latitude,
    double Longitude
) : IntegrationEvent
{
    public override string EventType => "user.location.updated";
}

// Order Events
public record OrderCreatedEvent(
    string OrderId,
    string ClientId,
    string? ProviderId,
    string ServiceCategory,
    string Title,
    decimal Price,
    double Latitude,
    double Longitude,
    string Address
) : IntegrationEvent
{
    public override string EventType => "order.created";
}

public record OrderAcceptedEvent(
    string OrderId,
    string ProviderId,
    string ClientId
) : IntegrationEvent
{
    public override string EventType => "order.accepted";
}

public record OrderStatusChangedEvent(
    string OrderId,
    string ClientId,
    string? ProviderId,
    OrderStatus OldStatus,
    OrderStatus NewStatus,
    string ChangedBy
) : IntegrationEvent
{
    public override string EventType => "order.status.changed";
}

public record OrderCompletedEvent(
    string OrderId,
    string ClientId,
    string ProviderId,
    decimal FinalPrice
) : IntegrationEvent
{
    public override string EventType => "order.completed";
}

public record OrderCancelledEvent(
    string OrderId,
    string ClientId,
    string? ProviderId,
    string CancelledBy,
    string? Reason
) : IntegrationEvent
{
    public override string EventType => "order.cancelled";
}

// Notification Events
public record NotificationEvent(
    string UserId,
    NotificationType Type,
    string Title,
    string Message,
    Dictionary<string, string>? Data
) : IntegrationEvent
{
    public override string EventType => "notification.send";
}

// Rating Events
public record RatingCreatedEvent(
    string RatingId,
    string OrderId,
    string FromUserId,
    string ToUserId,
    int Score,
    string? Comment
) : IntegrationEvent
{
    public override string EventType => "rating.created";
}

// Real-time location event for providers
public record ProviderLocationBroadcastEvent(
    string ProviderId,
    string OrderId,
    double Latitude,
    double Longitude,
    DateTime Timestamp
) : IntegrationEvent
{
    public override string EventType => "provider.location.broadcast";
}
