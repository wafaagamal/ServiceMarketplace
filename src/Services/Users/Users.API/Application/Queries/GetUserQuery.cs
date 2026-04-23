using MediatR;
using Shared.Contracts.Common;
using Shared.Contracts.DTOs;

namespace Users.API.Application.Queries;

public record GetUserQuery(string UserId) : IRequest<Result<UserDto>>;
