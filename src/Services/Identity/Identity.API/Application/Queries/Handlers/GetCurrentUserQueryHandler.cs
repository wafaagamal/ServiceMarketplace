using Identity.API.Models;
using MediatR;
using Microsoft.AspNetCore.Identity;
using Shared.Contracts.Common;
using Shared.Contracts.DTOs;

namespace Identity.API.Application.Queries.Handlers;

public sealed class GetCurrentUserQueryHandler : IRequestHandler<GetCurrentUserQuery, Result<UserDto>>
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ILogger<GetCurrentUserQueryHandler> _logger;

    public GetCurrentUserQueryHandler(
        UserManager<ApplicationUser> userManager,
        ILogger<GetCurrentUserQueryHandler> logger)
    {
        _userManager = userManager;
        _logger = logger;
    }

    public async Task<Result<UserDto>> Handle(GetCurrentUserQuery request, CancellationToken cancellationToken)
    {
        var user = await _userManager.FindByIdAsync(request.UserId);

        if (user == null)
        {
            _logger.LogWarning("User not found: {UserId}", request.UserId);
            return Result.Failure<UserDto>(Error.NotFound("User", request.UserId));
        }

        var userDto = new UserDto(
            Id: user.Id,
            Email: user.Email!,
            FirstName: user.FirstName,
            LastName: user.LastName,
            PhoneNumber: user.PhoneNumber,
            UserType: user.UserType,
            Rating: user.Rating,
            TotalReviews: user.TotalReviews,
            IsActive: user.IsActive,
            Latitude: user.Latitude,
            Longitude: user.Longitude,
            ServiceCategories: user.ServiceCategories
        );

        return Result.Success(userDto);
    }
}
