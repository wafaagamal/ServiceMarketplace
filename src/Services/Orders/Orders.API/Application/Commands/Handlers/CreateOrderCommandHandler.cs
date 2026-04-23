using MediatR;
using Orders.API.Data;
using Orders.API.Models;
using Shared.Contracts.Common;
using Shared.Contracts.DTOs;
using Shared.Contracts.Enums;
using Shared.Contracts.Events;
using Shared.Infrastructure.MessageBroker;

namespace Orders.API.Application.Commands.Handlers;

public class CreateOrderCommandHandler : IRequestHandler<CreateOrderCommand, Result<OrderDto>>
{
    private readonly OrdersDbContext _context;
    private readonly IMessagePublisher _messagePublisher;
    private readonly ILogger<CreateOrderCommandHandler> _logger;

    public CreateOrderCommandHandler(
        OrdersDbContext context,
        IMessagePublisher messagePublisher,
        ILogger<CreateOrderCommandHandler> logger)
    {
        _context = context;
        _messagePublisher = messagePublisher;
        _logger = logger;
    }

    public async Task<Result<OrderDto>> Handle(CreateOrderCommand request, CancellationToken cancellationToken)
    {
        var order = new Order
        {
            ClientId = request.UserId,
            ProviderId = request.ProviderId,
            ServiceCategory = request.ServiceCategory,
            Title = request.Title,
            Description = request.Description ?? string.Empty,
            Price = request.Price,
            Latitude = request.Latitude,
            Longitude = request.Longitude,
            Address = request.Address,
            ScheduledAt = request.ScheduledAt,
            Status = OrderStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };

        _context.Orders.Add(order);
        await _context.SaveChangesAsync(cancellationToken);

        // Add initial status history
        var statusHistory = new OrderStatusHistory
        {
            OrderId = order.Id,
            OldStatus = OrderStatus.Pending,
            NewStatus = OrderStatus.Pending,
            ChangedBy = request.UserId,
            Notes = "Order created"
        };
        _context.OrderStatusHistory.Add(statusHistory);
        await _context.SaveChangesAsync(cancellationToken);

        // Publish order created event
        var orderCreatedEvent = new OrderCreatedEvent(
            order.Id,
            order.ClientId,
            order.ProviderId,
            order.ServiceCategory,
            order.Title,
            order.Price,
            order.Latitude,
            order.Longitude,
            order.Address
        );

        await _messagePublisher.PublishAsync(
            orderCreatedEvent,
            RabbitMQExchanges.Orders,
            RabbitMQRoutingKeys.OrderCreated);

        _logger.LogInformation("Order {OrderId} created by user {UserId}", order.Id, request.UserId);

        return Result<OrderDto>.Success(MapToDto(order));
    }

    private static OrderDto MapToDto(Order order) => new(
        Id: order.Id,
        ClientId: order.ClientId,
        ProviderId: order.ProviderId,
        ServiceCategory: order.ServiceCategory,
        Title: order.Title,
        Description: order.Description,
        Price: order.Price,
        Status: order.Status,
        Latitude: order.Latitude,
        Longitude: order.Longitude,
        Address: order.Address,
        CreatedAt: order.CreatedAt,
        ScheduledAt: order.ScheduledAt,
        AcceptedAt: order.AcceptedAt,
        StartedAt: order.StartedAt,
        CompletedAt: order.CompletedAt,
        CancelledAt: order.CancelledAt,
        CancellationReason: order.CancellationReason
    );
}
