using MediatR;
using Microsoft.EntityFrameworkCore;
using Notifications.API.Data;
using Shared.Contracts.DTOs;

namespace Notifications.API.Application.Queries.Handlers;

public class GetNotificationsQueryHandler : IRequestHandler<GetNotificationsQuery, PagedResult<NotificationDto>>
{
    private readonly NotificationsDbContext _context;

    public GetNotificationsQueryHandler(NotificationsDbContext context)
    {
        _context = context;
    }

    public async Task<PagedResult<NotificationDto>> Handle(GetNotificationsQuery request, CancellationToken cancellationToken)
    {
        var query = _context.Notifications.Where(n => n.UserId == request.UserId);

        if (request.UnreadOnly == true)
            query = query.Where(n => !n.IsRead);

        var totalCount = await query.CountAsync(cancellationToken);

        var notifications = await query
            .OrderByDescending(n => n.CreatedAt)
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(n => new NotificationDto(
                n.Id,
                n.UserId,
                n.Type.ToString(),
                n.Title,
                n.Message,
                null,
                n.IsRead,
                n.CreatedAt,
                n.ReadAt
            ))
            .ToListAsync(cancellationToken);

        return new PagedResult<NotificationDto>(notifications, totalCount, request.Page, request.PageSize);
    }
}
