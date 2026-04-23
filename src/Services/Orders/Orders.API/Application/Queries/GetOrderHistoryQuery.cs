using MediatR;
using Orders.API.Models;

namespace Orders.API.Application.Queries;

public record GetOrderHistoryQuery(string OrderId) : IRequest<List<OrderStatusHistoryDto>>;

public record OrderStatusHistoryDto(
    string Id,
    string OrderId,
    string OldStatus,
    string NewStatus,
    string ChangedBy,
    string? Notes,
    DateTime ChangedAt
);
