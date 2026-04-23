using MediatR;
using Orders.API.Data;
using Orders.API.Models;
using Shared.Contracts.Common;
using Shared.Contracts.DTOs;

namespace Orders.API.Application.Queries.Handlers;

public class GetOrderQueryHandler : IRequestHandler<GetOrderQuery, Result<OrderDto>>
{
    private readonly OrdersDbContext _context;

    public GetOrderQueryHandler(OrdersDbContext context)
    {
        _context = context;
    }

    public async Task<Result<OrderDto>> Handle(GetOrderQuery request, CancellationToken cancellationToken)
    {
        var order = await _context.Orders.FindAsync(new object[] { request.OrderId }, cancellationToken);

        if (order == null)
        {
            return Result<OrderDto>.Failure(Error.NotFound("Order.NotFound", $"Order with ID '{request.OrderId}' was not found"));
        }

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
