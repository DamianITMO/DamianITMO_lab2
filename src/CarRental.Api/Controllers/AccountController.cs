using CarRental.Application.Abstractions.Services;
using CarRental.Application.Abstractions.UseCases;
using CarRental.Application.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CarRental.Api.Controllers;

[ApiController]
[Route("api/account")]
[Authorize]
[Produces("application/json")]
public class AccountController : ControllerBase
{
    private readonly IAccountService _accountService;
    private readonly ICurrentUserService _currentUserService;

    public AccountController(IAccountService accountService, ICurrentUserService currentUserService)
    {
        _accountService = accountService;
        _currentUserService = currentUserService;
    }

    [HttpPut("password")]
    [ProducesResponseType(typeof(AuthResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ChangePassword(
        [FromBody] ChangePasswordDto dto,
        CancellationToken cancellationToken = default)
    {
        Guid userId = RequireUserId();
        AuthResponseDto response = await _accountService.ChangePasswordAsync(userId, dto, cancellationToken);
        return Ok(response);
    }

    [HttpPut("email")]
    [ProducesResponseType(typeof(AuthResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> ChangeEmail(
        [FromBody] ChangeEmailDto dto,
        CancellationToken cancellationToken = default)
    {
        Guid userId = RequireUserId();
        AuthResponseDto response = await _accountService.ChangeEmailAsync(userId, dto, cancellationToken);
        return Ok(response);
    }

    private Guid RequireUserId()
    {
        Guid? userId = _currentUserService.UserId;
        if (userId is null)
            throw new UnauthorizedAccessException("User is not authenticated.");

        return userId.Value;
    }
}
