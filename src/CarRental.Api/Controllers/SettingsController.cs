using CarRental.Application.Abstractions.UseCases;
using CarRental.Application.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CarRental.Api.Controllers;

[ApiController]
[Route("api/settings")]
[Produces("application/json")]
public class SettingsController : ControllerBase
{
    private readonly ISystemSettingsService _settingsService;

    public SettingsController(ISystemSettingsService settingsService)
    {
        _settingsService = settingsService;
    }

    /// <summary>
    /// Get current fine multiplier.
    /// </summary>
    [HttpGet("fine-multiplier")]
    [Authorize(Roles = "Manager,Admin")]
    [ProducesResponseType(typeof(FineMultiplierDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetFineMultiplier(CancellationToken cancellationToken = default)
    {
        return Ok(await _settingsService.GetFineMultiplierAsync(cancellationToken));
    }

    /// <summary>
    /// Update fine multiplier (must be between 1 and 2).
    /// </summary>
    [HttpPut("fine-multiplier")]
    [Authorize(Roles = "Manager,Admin")]
    [ProducesResponseType(typeof(FineMultiplierDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> UpdateFineMultiplier(
        [FromBody] UpdateFineMultiplierDto dto,
        CancellationToken cancellationToken = default)
    {
        return Ok(await _settingsService.UpdateFineMultiplierAsync(dto, cancellationToken));
    }
}
