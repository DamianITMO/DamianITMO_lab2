using CarRental.Application.Abstractions.Services;
using System.Security.Claims;

namespace CarRental.Api.Services;

public class CurrentUserService : ICurrentUserService
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CurrentUserService(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public Guid? UserId
    {
        get
        {
            string? value = User.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? User.FindFirstValue("sub");

            return Guid.TryParse(value, out Guid userId) ? userId : null;
        }
    }

    public string? Username => User.Identity?.Name ?? User.FindFirstValue(ClaimTypes.Name);

    public IReadOnlyList<string> Roles =>
        User.FindAll(ClaimTypes.Role)
            .Select(claim => claim.Value)
            .ToList();

    public bool IsAuthenticated => User.Identity?.IsAuthenticated == true;

    private ClaimsPrincipal User =>
        _httpContextAccessor.HttpContext?.User ?? new ClaimsPrincipal(new ClaimsIdentity());
}
