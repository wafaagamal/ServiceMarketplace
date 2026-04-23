using MediatR;
using Orders.API.Data;
using Orders.API.Models;
using Shared.Contracts.Common;
using Shared.Contracts.DTOs;
using Shared.Contracts.Enums;
using Shared.Contracts.Events;
using Shared.Infrastructure.MessageBroker;

namespace Orders.API.Application.Commands.Handlers;

public class AcceptOrderCommandHandler : IRequestHandler<AcceptOrderCommand, Result<OrderDto>>
{
    private readonly OrdersDbContext _context;
    private readonly IMessagePublisher _messagePublisher;
    private readonly ILogger<AcceptOrderCommandHandler> _logger;

    public AcceptOrderCommandHandler(
        OrdersDbContext context,
        IMessagePublisher messagePublisher,
        ILogger<AcceptOrderCommandHandler> logger)
    {
        _context = context;
        _messagePublisher = messagePublisher;
        _logger = logger;
    }

    public async Task<Result<OrderDto>> Handle(AcceptOrderCommand request, CancellationToken cancellationToken)
    {
        var order = await _context.Orders.FindAsync(new object[] { request.OrderId }, cancellationToken);
        
        if (order == null)
        {
            return Result<OrderDto>.Failure(Error.NotFound("Order.NotFound", $"Order with ID '{request.OrderId}' was not found"));
        }

        if (order.Status != OrderStatus.Pending)
        {
            return Result<OrderDto>.Failure(Error.Validation("Order.InvalidStatus", 
                $"Order is not in pending status. Current status: {order.Status}"));
        }

        order.ProviderId = request.ProviderId;
        order.Status = OrderStatus.Accepted;
        order.AcceptedAt = DateTime.UtcNow;

        var statusHistory = new OrderStatusHistory
        {
            OrderId = order.Id,
            OldStatus = OrderStatus.Pending,
            NewStatus = OrderStatus.Accepted,
            ChangedBy = request.ProviderId,
            Notes = "Order accepted by provider"
        };
        _context.OrderStatusHistory.Add(statusHistory);

        await _context.SaveChangesAsync(cancellationToken);

        // Publish order accepted event
        var acceptedEvent = new OrderAcceptedEvent(order.Id, request.ProviderId, order.ClientId);
        await _messagePublisher.PublishAsync(acceptedEvent, RabbitMQExchanges.Orders, RabbitMQRoutingKeys.OrderAccepted);

        _logger.LogInformation("Order {OrderId} accepted by provider {ProviderId}", order.Id, request.ProviderId);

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
