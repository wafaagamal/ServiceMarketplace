using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Shared.Infrastructure.Exceptions;

namespace Shared.Infrastructure.Extensions;

/// <summary>
/// Extension methods for exception handling configuration
/// </summary>
public static class ExceptionHandlingExtensions
{
    /// <summary>
    /// Adds global exception handling middleware to the pipeline
    /// </summary>
    public static IApplicationBuilder UseGlobalExceptionHandler(this IApplicationBuilder app)
    {
        return app.UseMiddleware<GlobalExceptionHandlerMiddleware>();
    }
    
    /// <summary>
    /// Adds services required for exception handling
    /// </summary>
    public static IServiceCollection AddExceptionHandling(this IServiceCollection services)
    {
        // Add problem details for RFC 7807 compliance (optional)
        services.AddProblemDetails();
        return services;
    }
}
