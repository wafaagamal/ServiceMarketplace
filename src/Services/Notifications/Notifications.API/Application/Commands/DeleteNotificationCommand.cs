using MediatR;
using Shared.Contracts.Common;

namespace Notifications.API.Application.Commands;

public record DeleteNotificationCommand(
    string NotificationId,
    string UserId
) : IRequest<Result<bool>>;
