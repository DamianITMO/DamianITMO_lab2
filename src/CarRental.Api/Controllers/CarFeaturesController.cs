using CarRental.Application.Abstractions.UseCases;
using CarRental.Application.Common;
using CarRental.Application.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CarRental.Api.Controllers;

[ApiController]
[Route("api/car-features")]
[Produces("application/json")]
public class CarFeaturesController : ControllerBase
{
    private readonly ICarFeatureService _carFeatureService;

    public CarFeaturesController(ICarFeatureService carFeatureService)
    {
        _carFeatureService = carFeatureService;
    }

    /// <summary>
    /// Список активных (не soft-deleted) особенностей. Можно фильтровать по carId.
    /// </summary>
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(typeof(PagedResult<CarFeatureDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetFeatures(
        [FromQuery] Guid? carId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        PagedResult<CarFeatureDto> result = await _carFeatureService.GetFeaturesAsync(
            carId,
            page,
            pageSize,
            cancellationToken);

        return Ok(result);
    }

    /// <summary>
    /// Все активные особенности конкретного автомобиля.
    /// </summary>
    [HttpGet("by-car/{carId:guid}")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(IReadOnlyList<CarFeatureDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetByCarId(
        Guid carId,
        CancellationToken cancellationToken = default)
    {
        IReadOnlyList<CarFeatureDto> features = await _carFeatureService.GetByCarIdAsync(carId, cancellationToken);
        return Ok(features);
    }

    [HttpGet("{id:guid}")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(CarFeatureDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        CarFeatureDto? feature = await _carFeatureService.GetByIdAsync(id, cancellationToken);
        return feature is null ? NotFound() : Ok(feature);
    }

    [HttpPost]
    [Authorize(Roles = "Manager,Admin")]
    [ProducesResponseType(typeof(CarFeatureDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Create(
        [FromBody] CreateCarFeatureDto dto,
        CancellationToken cancellationToken = default)
    {
        CarFeatureDto feature = await _carFeatureService.CreateAsync(dto, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = feature.Id }, feature);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = "Manager,Admin")]
    [ProducesResponseType(typeof(CarFeatureDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(
        Guid id,
        [FromBody] UpdateCarFeatureDto dto,
        CancellationToken cancellationToken = default)
    {
        CarFeatureDto feature = await _carFeatureService.UpdateAsync(id, dto, cancellationToken);
        return Ok(feature);
    }

    /// <summary>
    /// Soft delete: запись помечается IsDeleted / DeletedAt, физически не удаляется.
    /// </summary>
    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "Manager,Admin")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> SoftDelete(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        await _carFeatureService.SoftDeleteAsync(id, cancellationToken);
        return NoContent();
    }

    /// <summary>
    /// Восстановление soft-deleted записи.
    /// </summary>
    [HttpPost("{id:guid}/restore")]
    [Authorize(Roles = "Manager,Admin")]
    [ProducesResponseType(typeof(CarFeatureDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Restore(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        CarFeatureDto feature = await _carFeatureService.RestoreAsync(id, cancellationToken);
        return Ok(feature);
    }
}
