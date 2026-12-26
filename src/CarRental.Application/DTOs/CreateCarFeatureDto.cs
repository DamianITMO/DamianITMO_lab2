using System.ComponentModel.DataAnnotations;

namespace CarRental.Application.DTOs;

public sealed record CreateCarFeatureDto(
    [Required]
    Guid CarId,

    [Required, StringLength(100, MinimumLength = 1)]
    string Name,

    [StringLength(500)]
    string? Description = null);
