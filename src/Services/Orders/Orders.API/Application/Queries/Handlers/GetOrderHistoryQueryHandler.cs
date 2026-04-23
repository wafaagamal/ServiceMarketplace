using MediatR;
using Microsoft.EntityFrameworkCore;
using Orders.API.Data;

namespace Orders.API.Application.Queries.Handlers;

public class GetOrderHistoryQueryHandler : IRequestHandler<GetOrderHistoryQuery, List<OrderStatusHistoryDto>>
{
    private readonly OrdersDbContext _context;

    public GetOrderHistoryQueryHandler(OrdersDbContext context)
    {
        _context = context;
    }

    public async Task<List<OrderStatusHistoryDto>> Handle(GetOrderHistoryQuery request, CancellationToken cancellationToken)
    {
        var history = await _context.OrderStatusHistory
            .Where(h => h.OrderId == request.OrderId)
            .OrderByDescending(h => h.ChangedAt)
            .Select(h => new OrderStatusHistoryDto(
                h.Id,
                h.OrderId,
                h.OldStatus.ToString(),
                h.NewStatus.ToString(),
                h.ChangedBy,
                h.Notes,
                h.ChangedAt
            ))
            .ToListAsync(cancellationToken);

        return history;
    }
}
