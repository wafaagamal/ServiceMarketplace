using MediatR;
using Shared.Contracts.Common;
using Shared.Contracts.DTOs;
using Shared.Contracts.Enums;

namespace Identity.API.Application.Commands;

/// <summary>
/// Command for user registration
/// </summary>
public sealed record RegisterCommand(
    string Email,
    string Password,
    string ConfirmPassword,
    string FirstName,
    string LastName,
    string? PhoneNumber,
    UserType UserType
) : IRequest<Result<TokenDto>>;
