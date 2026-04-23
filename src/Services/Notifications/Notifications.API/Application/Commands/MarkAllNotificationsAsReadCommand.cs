using MediatR;
using Shared.Contracts.Common;

namespace Notifications.API.Application.Commands;

public record MarkAllNotificationsAsReadCommand(
    string UserId
) : IRequest<Result<int>>;
