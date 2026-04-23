using MediatR;
using Shared.Contracts.Common;
using Shared.Contracts.DTOs;

namespace Identity.API.Application.Commands;

/// <summary>
/// Command for user login
/// </summary>
public sealed record LoginCommand(
    string Email,
    string Password
) : IRequest<Result<TokenDto>>;
