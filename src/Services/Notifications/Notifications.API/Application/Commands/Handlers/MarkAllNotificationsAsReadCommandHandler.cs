using MediatR;
using Microsoft.EntityFrameworkCore;
using Notifications.API.Data;
using Shared.Contracts.Common;

namespace Notifications.API.Application.Commands.Handlers;

public class MarkAllNotificationsAsReadCommandHandler : IRequestHandler<MarkAllNotificationsAsReadCommand, Result<int>>
{
    private readonly NotificationsDbContext _context;

    public MarkAllNotificationsAsReadCommandHandler(NotificationsDbContext context)
    {
        _context = context;
    }

    public async Task<Result<int>> Handle(MarkAllNotificationsAsReadCommand request, CancellationToken cancellationToken)
    {
        var count = await _context.Notifications
            .Where(n => n.UserId == request.UserId && !n.IsRead)
            .ExecuteUpdateAsync(s => s
                .SetProperty(n => n.IsRead, true)
                .SetProperty(n => n.ReadAt, DateTime.UtcNow), 
                cancellationToken);

        return Result<int>.Success(count);
    }
}
