using CarRental.Api.Services;
using CarRental.Application.Abstractions.Services;
using CarRental.Application.Abstractions.UseCases;
using CarRental.Application.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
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
        services.AddScoped<ISystemSettingsService, SystemSettingsService>();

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
            });

        services.AddAuthorization();

        return services;
    }
}
