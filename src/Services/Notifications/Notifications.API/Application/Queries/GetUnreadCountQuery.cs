using MediatR;

namespace Notifications.API.Application.Queries;

public record GetUnreadCountQuery(string UserId) : IRequest<int>;
