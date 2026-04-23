using MediatR;
using Microsoft.EntityFrameworkCore;
using Orders.API.Data;
using Orders.API.Models;
using Shared.Contracts.DTOs;

namespace Orders.API.Application.Queries.Handlers;

public class GetMyOrdersQueryHandler : IRequestHandler<GetMyOrdersQuery, PagedResult<OrderDto>>
{
    private readonly OrdersDbContext _context;

    public GetMyOrdersQueryHandler(OrdersDbContext context)
    {
        _context = context;
    }

    public async Task<PagedResult<OrderDto>> Handle(GetMyOrdersQuery request, CancellationToken cancellationToken)
    {
        var query = _context.Orders
            .Where(o => o.ClientId == request.UserId || o.ProviderId == request.UserId);

        if (request.Status.HasValue)
            query = query.Where(o => o.Status == request.Status.Value);

        var totalCount = await query.CountAsync(cancellationToken);

        var orders = await query
            .OrderByDescending(o => o.CreatedAt)
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .ToListAsync(cancellationToken);

        var orderDtos = orders.Select(MapToDto).ToList();

        return new PagedResult<OrderDto>(orderDtos, totalCount, request.Page, request.PageSize);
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
