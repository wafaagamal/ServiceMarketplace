using MediatR;
using Notifications.API.Models;
using Shared.Contracts.DTOs;

namespace Notifications.API.Application.Queries;

public record GetNotificationsQuery(
    string UserId,
    bool? UnreadOnly,
    int Page = 1,
    int PageSize = 20
) : IRequest<PagedResult<NotificationDto>>;

public record NotificationDto(
    string Id,
    string UserId,
    string Type,
    string Title,
    string Message,
    string? RelatedEntityId,
    bool IsRead,
    DateTime CreatedAt,
    DateTime? ReadAt
);
