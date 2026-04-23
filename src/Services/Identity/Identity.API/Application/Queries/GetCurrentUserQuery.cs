using MediatR;
using Shared.Contracts.Common;
using Shared.Contracts.DTOs;

namespace Identity.API.Application.Queries;

/// <summary>
/// Query for getting current authenticated user information
/// </summary>
public sealed record GetCurrentUserQuery(string UserId) : IRequest<Result<UserDto>>;
