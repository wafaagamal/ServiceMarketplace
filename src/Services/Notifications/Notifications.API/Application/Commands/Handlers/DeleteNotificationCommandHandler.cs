using MediatR;
using Microsoft.EntityFrameworkCore;
using Notifications.API.Data;
using Shared.Contracts.Common;

namespace Notifications.API.Application.Commands.Handlers;

public class DeleteNotificationCommandHandler : IRequestHandler<DeleteNotificationCommand, Result<bool>>
{
    private readonly NotificationsDbContext _context;

    public DeleteNotificationCommandHandler(NotificationsDbContext context)
    {
        _context = context;
    }

    public async Task<Result<bool>> Handle(DeleteNotificationCommand request, CancellationToken cancellationToken)
    {
        var notification = await _context.Notifications
            .FirstOrDefaultAsync(n => n.Id == request.NotificationId && n.UserId == request.UserId, cancellationToken);

        if (notification == null)
        {
            return Result<bool>.Failure(Error.NotFound("Notification.NotFound", 
                $"Notification with ID '{request.NotificationId}' was not found"));
        }

        _context.Notifications.Remove(notification);
        await _context.SaveChangesAsync(cancellationToken);

        return Result<bool>.Success(true);
    }
}
