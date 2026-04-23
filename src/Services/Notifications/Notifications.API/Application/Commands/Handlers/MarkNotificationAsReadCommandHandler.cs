using MediatR;
using Microsoft.EntityFrameworkCore;
using Notifications.API.Data;
using Shared.Contracts.Common;

namespace Notifications.API.Application.Commands.Handlers;

public class MarkNotificationAsReadCommandHandler : IRequestHandler<MarkNotificationAsReadCommand, Result<bool>>
{
    private readonly NotificationsDbContext _context;

    public MarkNotificationAsReadCommandHandler(NotificationsDbContext context)
    {
        _context = context;
    }

    public async Task<Result<bool>> Handle(MarkNotificationAsReadCommand request, CancellationToken cancellationToken)
    {
        var notification = await _context.Notifications
            .FirstOrDefaultAsync(n => n.Id == request.NotificationId && n.UserId == request.UserId, cancellationToken);

        if (notification == null)
        {
            return Result<bool>.Failure(Error.NotFound("Notification.NotFound", 
                $"Notification with ID '{request.NotificationId}' was not found"));
        }

        notification.IsRead = true;
        notification.ReadAt = DateTime.UtcNow;

        await _context.SaveChangesAsync(cancellationToken);

        return Result<bool>.Success(true);
    }
}
