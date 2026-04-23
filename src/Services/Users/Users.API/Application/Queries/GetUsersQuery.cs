using MediatR;
using Shared.Contracts.DTOs;
using Shared.Contracts.Enums;

namespace Users.API.Application.Queries;

public record GetUsersQuery(
    UserType? UserType,
    bool? IsActive,
    int Page = 1,
    int PageSize = 10
) : IRequest<PagedResult<UserDto>>;
