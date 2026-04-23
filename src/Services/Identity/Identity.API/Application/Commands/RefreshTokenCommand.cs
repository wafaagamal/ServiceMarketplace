using MediatR;
using Shared.Contracts.Common;
using Shared.Contracts.DTOs;

namespace Identity.API.Application.Commands;

/// <summary>
/// Command for refreshing authentication token
/// </summary>
public sealed record RefreshTokenCommand(
    string RefreshToken
) : IRequest<Result<TokenDto>>;
