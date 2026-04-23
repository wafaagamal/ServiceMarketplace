using MediatR;
using Shared.Contracts.DTOs;
using Shared.Contracts.Enums;

namespace Orders.API.Application.Queries;

public record GetOrdersQuery(
    OrderStatus? Status,
    string? ServiceCategory,
    DateTime? FromDate,
    DateTime? ToDate,
    int Page = 1,
    int PageSize = 10
) : IRequest<PagedResult<OrderDto>>;
