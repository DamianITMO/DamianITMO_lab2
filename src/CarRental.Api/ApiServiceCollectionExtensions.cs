using CarRental.Api.Services;
using CarRental.Application.Abstractions.Repositories;
using CarRental.Application.Abstractions.Services;
using CarRental.Application.Abstractions.UseCases;
using CarRental.Application.Services;
using CarRental.Domain.Entities;
using CarRental.Infrastructure.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Security.Claims;
using System.Text;

namespace CarRental.Api;

public static class ApiServiceCollectionExtensions
{
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        services.AddScoped<ICurrentUserService, CurrentUserService>();
        services.AddScoped<ICarCatalogService, CarCatalogService>();
        services.AddScoped<IRentalRequestService, RentalRequestService>();
        services.AddScoped<IUserManagementService, UserManagementService>();
        services.AddScoped<IRentalPricingService, RentalPricingService>();
        services.AddScoped<IRentalEligibilityService, RentalEligibilityService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IAccountService, AccountService>();

        return services;
    }

    public static IServiceCollection AddJwtAuthentication(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        string jwtSecret = configuration["JwtSettings:Secret"]
            ?? throw new InvalidOperationException("JWT secret is not configured.");
        string jwtIssuer = configuration["JwtSettings:Issuer"] ?? "CarRentalApi";
        string jwtAudience = configuration["JwtSettings:Audience"] ?? "CarRentalClient";

        services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = jwtIssuer,
                    ValidAudience = jwtAudience,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret)),
                };

                options.Events = new JwtBearerEvents
                {
                    OnTokenValidated = async context =>
                    {
                        ClaimsPrincipal principal = context.Principal
                            ?? throw new InvalidOperationException("Principal is missing after token validation.");

                        string? userIdValue = principal.FindFirstValue(ClaimTypes.NameIdentifier)
                            ?? principal.FindFirstValue("sub");
                        string? stampFromToken = principal.FindFirstValue(JwtTokenGenerator.SecurityStampClaimType);

                        if (string.IsNullOrEmpty(userIdValue)
                            || !Guid.TryParse(userIdValue, out Guid userId)
                            || string.IsNullOrEmpty(stampFromToken))
                        {
                            context.Fail("Token is missing required claims.");
                            return;
                        }

                        IUserRepository userRepository = context.HttpContext.RequestServices
                            .GetRequiredService<IUserRepository>();

                        User? user = await userRepository.GetByIdWithRolesAsync(userId, context.HttpContext.RequestAborted);
                        if (user is null || !string.Equals(user.SecurityStamp, stampFromToken, StringComparison.Ordinal))
                        {
                            context.Fail("Token has been invalidated.");
                            return;
                        }
                    },
                };
            });

        services.AddAuthorization();

        return services;
    }
}
