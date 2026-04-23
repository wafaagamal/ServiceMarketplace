using MediatR;
using Orders.API.Data;
using Orders.API.Models;
using Shared.Contracts.Common;
using Shared.Contracts.DTOs;
using Shared.Contracts.Enums;
using Shared.Contracts.Events;
using Shared.Infrastructure.MessageBroker;

namespace Orders.API.Application.Commands.Handlers;

public class UpdateOrderStatusCommandHandler : IRequestHandler<UpdateOrderStatusCommand, Result<OrderDto>>
{
    private readonly OrdersDbContext _context;
    private readonly IMessagePublisher _messagePublisher;
    private readonly ILogger<UpdateOrderStatusCommandHandler> _logger;

    public UpdateOrderStatusCommandHandler(
        OrdersDbContext context,
        IMessagePublisher messagePublisher,
        ILogger<UpdateOrderStatusCommandHandler> logger)
    {
        _context = context;
        _messagePublisher = messagePublisher;
        _logger = logger;
    }

    public async Task<Result<OrderDto>> Handle(UpdateOrderStatusCommand request, CancellationToken cancellationToken)
    {
        var order = await _context.Orders.FindAsync(new object[] { request.OrderId }, cancellationToken);
        
        if (order == null)
        {
            return Result<OrderDto>.Failure(Error.NotFound("Order.NotFound", $"Order with ID '{request.OrderId}' was not found"));
        }

        if (!IsValidStatusTransition(order.Status, request.NewStatus))
        {
            return Result<OrderDto>.Failure(Error.Validation("Order.InvalidTransition", 
                $"Invalid status transition from {order.Status} to {request.NewStatus}"));
        }

        var oldStatus = order.Status;
        order.Status = request.NewStatus;

        // Update timestamps based on new status
        switch (request.NewStatus)
        {
            case OrderStatus.Accepted:
                order.AcceptedAt = DateTime.UtcNow;
                break;
            case OrderStatus.InProgress:
                order.StartedAt = DateTime.UtcNow;
                break;
            case OrderStatus.Completed:
                order.CompletedAt = DateTime.UtcNow;
                break;
            case OrderStatus.Cancelled:
                order.CancelledAt = DateTime.UtcNow;
                break;
        }

        // Add status history
        var statusHistory = new OrderStatusHistory
        {
            OrderId = order.Id,
            OldStatus = oldStatus,
            NewStatus = request.NewStatus,
            ChangedBy = request.UserId
        };
        _context.OrderStatusHistory.Add(statusHistory);

        await _context.SaveChangesAsync(cancellationToken);

        // Publish status changed event
        var statusChangedEvent = new OrderStatusChangedEvent(
            order.Id,
            order.ClientId,
            order.ProviderId,
            oldStatus,
            request.NewStatus,
            request.UserId
        );

        await _messagePublisher.PublishAsync(
            statusChangedEvent,
            RabbitMQExchanges.Orders,
            RabbitMQRoutingKeys.OrderStatusChanged);

        // Publish specific events for completed
        if (request.NewStatus == OrderStatus.Completed && order.ProviderId != null)
        {
            var completedEvent = new OrderCompletedEvent(order.Id, order.ClientId, order.ProviderId, order.Price);
            await _messagePublisher.PublishAsync(completedEvent, RabbitMQExchanges.Orders, RabbitMQRoutingKeys.OrderCompleted);
        }

        _logger.LogInformation("Order {OrderId} status changed from {OldStatus} to {NewStatus}", 
            order.Id, oldStatus, request.NewStatus);

        return Result<OrderDto>.Success(MapToDto(order));
    }

    private static bool IsValidStatusTransition(OrderStatus current, OrderStatus next)
    {
        return (current, next) switch
        {
            (OrderStatus.Pending, OrderStatus.Accepted) => true,
            (OrderStatus.Pending, OrderStatus.Cancelled) => true,
            (OrderStatus.Accepted, OrderStatus.InProgress) => true,
            (OrderStatus.Accepted, OrderStatus.Cancelled) => true,
            (OrderStatus.InProgress, OrderStatus.Completed) => true,
            (OrderStatus.InProgress, OrderStatus.Disputed) => true,
            (OrderStatus.Completed, OrderStatus.Disputed) => true,
            _ => false
        };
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
