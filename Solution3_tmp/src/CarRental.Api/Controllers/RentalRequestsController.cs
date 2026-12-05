using CarRental.Application.Abstractions.Services;
using CarRental.Application.Abstractions.UseCases;
using CarRental.Application.DTOs;
using CarRental.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CarRental.Api.Controllers;

[ApiController]
[Route("api/rental-requests")]
[Authorize]
[Produces("application/json")]
public class RentalRequestsController : ControllerBase
{
    private readonly IRentalRequestService _rentalRequestService;

    private readonly ICurrentUserService _currentUserService;

    public RentalRequestsController(
        IRentalRequestService rentalRequestService,
        ICurrentUserService currentUserService)
    {
        _rentalRequestService = rentalRequestService;
        _currentUserService = currentUserService;
    }

    [HttpPost]
    [Authorize(Roles = "Client")]
    [ProducesResponseType(typeof(RentalRequestDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateRequest(
        [FromBody] CreateRentalRequestDto dto,
        CancellationToken cancellationToken = default)
    {
        Guid clientId = _currentUserService.UserId
            ?? throw new UnauthorizedAccessException("Current user is not authenticated.");

        RentalRequestDto request = await _rentalRequestService.CreateRequestAsync(dto, clientId, cancellationToken);

        return Created(string.Empty, request);
    }

    [HttpGet]
    [ProducesResponseType(typeof(Application.Common.PagedResult<RentalRequestDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetRequests(
        [FromQuery] RentalRequestStatus? status,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        Guid currentUserId = _currentUserService.UserId
            ?? throw new UnauthorizedAccessException("Current user is not authenticated.");
        bool isManager = _currentUserService.Roles.Contains(nameof(UserRole.Manager))
            || _currentUserService.Roles.Contains(nameof(UserRole.Admin));

        return Ok(await _rentalRequestService.GetRequestsAsync(
            currentUserId,
            isManager,
            status,
            page,
            pageSize,
            cancellationToken));
    }

    [HttpPost("{id:guid}/approve")]
    [Authorize(Roles = "Manager,Admin")]
    [ProducesResponseType(typeof(RentalContractDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ApproveRequest(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        RentalContractDto contract = await _rentalRequestService.ApproveRequestAsync(id, cancellationToken);

        return Ok(contract);
    }

    [HttpPost("{id:guid}/reject")]
    [Authorize(Roles = "Manager,Admin")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RejectRequest(
        Guid id,
        [FromBody] RejectRentalRequestDto dto,
        CancellationToken cancellationToken = default)
    {
        await _rentalRequestService.RejectRequestAsync(id, dto.Reason, cancellationToken);

        return NoContent();
    }

    [HttpPost("{id:guid}/complete")]
    [Authorize(Roles = "Manager,Admin")]
    [ProducesResponseType(typeof(RentalContractDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CompleteRental(
        Guid id,
        [FromBody] CompleteRentalDto dto,
        CancellationToken cancellationToken = default)
    {
        RentalContractDto contract = await _rentalRequestService.CompleteRentalAsync(id, dto, cancellationToken);

        return Ok(contract);
    }
}
