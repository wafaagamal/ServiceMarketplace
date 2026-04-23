using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Options;
using Notifications.API.Data;
using Notifications.API.Hubs;
using Notifications.API.Models;
using Shared.Contracts.Enums;
using Shared.Contracts.Events;
using Shared.Infrastructure.MessageBroker;

namespace Notifications.API.Consumers;

public class OrderEventsConsumer : RabbitMQConsumerBase
{
    private readonly IHubContext<NotificationHub, INotificationClient> _hubContext;

    protected override string QueueName => "notifications.order.events.queue";
    protected override string Exchange => RabbitMQExchanges.Orders;
    protected override string RoutingKey => "order.#";

    public OrderEventsConsumer(
        IServiceScopeFactory scopeFactory,
        IOptions<RabbitMQSettings> settings,
        IHubContext<NotificationHub, INotificationClient> hubContext,
        ILogger<OrderEventsConsumer> logger)
        : base(scopeFactory, settings, logger)
    {
        _hubContext = hubContext;
    }

    protected override async Task ProcessMessageAsync(string message, CancellationToken cancellationToken)
    {
        // Try to deserialize as different event types
        var orderCreated = DeserializeMessage<OrderCreatedEvent>(message);
        if (orderCreated != null && orderCreated.EventType == "order.created")
        {
            await HandleOrderCreated(orderCreated, cancellationToken);
            return;
        }

        var orderStatusChanged = DeserializeMessage<OrderStatusChangedEvent>(message);
        if (orderStatusChanged != null && orderStatusChanged.EventType == "order.status.changed")
        {
            await HandleOrderStatusChanged(orderStatusChanged, cancellationToken);
            return;
        }

        var orderAccepted = DeserializeMessage<OrderAcceptedEvent>(message);
        if (orderAccepted != null && orderAccepted.EventType == "order.accepted")
        {
            await HandleOrderAccepted(orderAccepted, cancellationToken);
            return;
        }

        var orderCompleted = DeserializeMessage<OrderCompletedEvent>(message);
        if (orderCompleted != null && orderCompleted.EventType == "order.completed")
        {
            await HandleOrderCompleted(orderCompleted, cancellationToken);
            return;
        }
    }

    private async Task HandleOrderCreated(OrderCreatedEvent evt, CancellationToken cancellationToken)
    {
        using var scope = CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<NotificationsDbContext>();

        // Notify client
        var notification = new Notification
        {
            UserId = evt.ClientId,
            Type = NotificationType.OrderCreated,
            Title = "Order Created",
            Message = $"Your order '{evt.Title}' has been created successfully.",
            Data = new Dictionary<string, string> { { "orderId", evt.OrderId } }
        };

        context.Notifications.Add(notification);
        await context.SaveChangesAsync(cancellationToken);

        await _hubContext.Clients.Group($"user_{evt.ClientId}")
            .ReceiveNotification(new NotificationMessage(
                notification.Id,
                notification.Type.ToString(),
                notification.Title,
                notification.Message,
                notification.Data,
                notification.CreatedAt
            ));

        // Broadcast to nearby providers
        var areaGroup = $"area_{Math.Round(evt.Latitude, 1)}_{Math.Round(evt.Longitude, 1)}";
        await _hubContext.Clients.Group(areaGroup)
            .NewOrderNearby(new NewOrderMessage(
                evt.OrderId,
                evt.Title,
                evt.ServiceCategory,
                evt.Price,
                evt.Latitude,
                evt.Longitude,
                evt.Address
            ));
    }

    private async Task HandleOrderStatusChanged(OrderStatusChangedEvent evt, CancellationToken cancellationToken)
    {
        using var scope = CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<NotificationsDbContext>();

        var statusMessage = evt.NewStatus switch
        {
            OrderStatus.Accepted => "Your order has been accepted by a provider.",
            OrderStatus.InProgress => "Your order is now in progress.",
            OrderStatus.Completed => "Your order has been completed.",
            OrderStatus.Cancelled => "Your order has been cancelled.",
            _ => $"Your order status has changed to {evt.NewStatus}."
        };

        var notification = new Notification
        {
            UserId = evt.ClientId,
            Type = GetNotificationType(evt.NewStatus),
            Title = "Order Status Update",
            Message = statusMessage,
            Data = new Dictionary<string, string> 
            { 
                { "orderId", evt.OrderId },
                { "status", evt.NewStatus.ToString() }
            }
        };

        context.Notifications.Add(notification);
        await context.SaveChangesAsync(cancellationToken);

        // Notify client
        await _hubContext.Clients.Group($"user_{evt.ClientId}")
            .ReceiveNotification(new NotificationMessage(
                notification.Id,
                notification.Type.ToString(),
                notification.Title,
                notification.Message,
                notification.Data,
                notification.CreatedAt
            ));

        // Notify order subscribers
        await _hubContext.Clients.Group($"order_{evt.OrderId}")
            .OrderStatusUpdate(new OrderStatusUpdateMessage(
                evt.OrderId,
                evt.NewStatus.ToString(),
                evt.ProviderId,
                DateTime.UtcNow
            ));
    }

    private async Task HandleOrderAccepted(OrderAcceptedEvent evt, CancellationToken cancellationToken)
    {
        using var scope = CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<NotificationsDbContext>();

        var notification = new Notification
        {
            UserId = evt.ClientId,
            Type = NotificationType.OrderAccepted,
            Title = "Order Accepted",
            Message = "A provider has accepted your order and will start soon.",
            Data = new Dictionary<string, string> 
            { 
                { "orderId", evt.OrderId },
                { "providerId", evt.ProviderId }
            }
        };

        context.Notifications.Add(notification);
        await context.SaveChangesAsync(cancellationToken);

        await _hubContext.Clients.Group($"user_{evt.ClientId}")
            .ReceiveNotification(new NotificationMessage(
                notification.Id,
                notification.Type.ToString(),
                notification.Title,
                notification.Message,
                notification.Data,
                notification.CreatedAt
            ));
    }

    private async Task HandleOrderCompleted(OrderCompletedEvent evt, CancellationToken cancellationToken)
    {
        using var scope = CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<NotificationsDbContext>();

        // Notify both client and provider
        var clientNotification = new Notification
        {
            UserId = evt.ClientId,
            Type = NotificationType.OrderCompleted,
            Title = "Order Completed",
            Message = "Your order has been completed. Please rate your experience.",
            Data = new Dictionary<string, string> { { "orderId", evt.OrderId } }
        };

        var providerNotification = new Notification
        {
            UserId = evt.ProviderId,
            Type = NotificationType.PaymentReceived,
            Title = "Order Completed",
            Message = $"Order completed successfully. Payment of ${evt.FinalPrice} will be processed.",
            Data = new Dictionary<string, string> { { "orderId", evt.OrderId } }
        };

        context.Notifications.AddRange(clientNotification, providerNotification);
        await context.SaveChangesAsync(cancellationToken);

        await _hubContext.Clients.Group($"user_{evt.ClientId}")
            .ReceiveNotification(new NotificationMessage(
                clientNotification.Id,
                clientNotification.Type.ToString(),
                clientNotification.Title,
                clientNotification.Message,
                clientNotification.Data,
                clientNotification.CreatedAt
            ));

        await _hubContext.Clients.Group($"user_{evt.ProviderId}")
            .ReceiveNotification(new NotificationMessage(
                providerNotification.Id,
                providerNotification.Type.ToString(),
                providerNotification.Title,
                providerNotification.Message,
                providerNotification.Data,
                providerNotification.CreatedAt
            ));
    }

    private static NotificationType GetNotificationType(OrderStatus status) => status switch
    {
        OrderStatus.Accepted => NotificationType.OrderAccepted,
        OrderStatus.InProgress => NotificationType.OrderStarted,
        OrderStatus.Completed => NotificationType.OrderCompleted,
        OrderStatus.Cancelled => NotificationType.OrderCancelled,
        _ => NotificationType.OrderCreated
    };
}
