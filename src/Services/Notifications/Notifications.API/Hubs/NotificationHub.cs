using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Notifications.API.Data;
using Notifications.API.Models;

namespace Notifications.API.Hubs;

public interface INotificationClient
{
    Task ReceiveNotification(NotificationMessage notification);
    Task OrderStatusUpdate(OrderStatusUpdateMessage message);
    Task ProviderLocationUpdate(LocationUpdateMessage message);
    Task NewOrderNearby(NewOrderMessage message);
}

public record NotificationMessage(
    string Id,
    string Type,
    string Title,
    string Message,
    Dictionary<string, string>? Data,
    DateTime CreatedAt
);

public record OrderStatusUpdateMessage(
    string OrderId,
    string Status,
    string? ProviderId,
    DateTime UpdatedAt
);

public record LocationUpdateMessage(
    string ProviderId,
    string OrderId,
    double Latitude,
    double Longitude,
    DateTime Timestamp
);

public record NewOrderMessage(
    string OrderId,
    string Title,
    string ServiceCategory,
    decimal Price,
    double Latitude,
    double Longitude,
    string Address
);

[Authorize]
public class NotificationHub : Hub<INotificationClient>
{
    private readonly NotificationsDbContext _context;
    private readonly ILogger<NotificationHub> _logger;

    public NotificationHub(NotificationsDbContext context, ILogger<NotificationHub> logger)
    {
        _context = context;
        _logger = logger;
    }

    public override async Task OnConnectedAsync()
    {
        var userId = Context.User?.FindFirstValue(ClaimTypes.NameIdentifier);
        
        if (!string.IsNullOrEmpty(userId))
        {
            // Add user to their personal group
            await Groups.AddToGroupAsync(Context.ConnectionId, $"user_{userId}");

            // Store connection in database
            var connection = new UserConnection
            {
                UserId = userId,
                ConnectionId = Context.ConnectionId,
                ConnectedAt = DateTime.UtcNow,
                IsActive = true
            };

            _context.UserConnections.Add(connection);
            await _context.SaveChangesAsync();

            _logger.LogInformation("User {UserId} connected with connection {ConnectionId}", 
                userId, Context.ConnectionId);
        }

        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        var userId = Context.User?.FindFirstValue(ClaimTypes.NameIdentifier);
        
        if (!string.IsNullOrEmpty(userId))
        {
            // Update connection status
            var connection = await _context.UserConnections
                .FirstOrDefaultAsync(c => c.ConnectionId == Context.ConnectionId);

            if (connection != null)
            {
                connection.IsActive = false;
                connection.DisconnectedAt = DateTime.UtcNow;
                await _context.SaveChangesAsync();
            }

            _logger.LogInformation("User {UserId} disconnected", userId);
        }

        await base.OnDisconnectedAsync(exception);
    }

    // Allow providers to subscribe to orders in their area
    public async Task SubscribeToArea(double latitude, double longitude, double radiusKm)
    {
        var userId = Context.User?.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId)) return;

        // Create a geohash-based group for the area (simplified)
        var areaGroup = $"area_{Math.Round(latitude, 1)}_{Math.Round(longitude, 1)}";
        await Groups.AddToGroupAsync(Context.ConnectionId, areaGroup);

        _logger.LogInformation("User {UserId} subscribed to area {Area}", userId, areaGroup);
    }

    // Allow subscription to specific order updates
    public async Task SubscribeToOrder(string orderId)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, $"order_{orderId}");
        _logger.LogInformation("Connection {ConnectionId} subscribed to order {OrderId}", 
            Context.ConnectionId, orderId);
    }

    public async Task UnsubscribeFromOrder(string orderId)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"order_{orderId}");
    }

    // Provider can broadcast location during active order
    public async Task BroadcastLocation(string orderId, double latitude, double longitude)
    {
        var userId = Context.User?.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId)) return;

        var message = new LocationUpdateMessage(
            userId,
            orderId,
            latitude,
            longitude,
            DateTime.UtcNow
        );

        // Broadcast to order subscribers
        await Clients.Group($"order_{orderId}").ProviderLocationUpdate(message);
    }
}
