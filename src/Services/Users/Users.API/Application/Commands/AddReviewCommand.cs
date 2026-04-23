using MediatR;
using Shared.Contracts.Common;
using Shared.Contracts.DTOs;

namespace Users.API.Application.Commands;

public record AddReviewCommand(
    string UserId,
    string ReviewerId,
    string OrderId,
    int Rating,
    string? Comment
) : IRequest<Result<UserDto>>;
