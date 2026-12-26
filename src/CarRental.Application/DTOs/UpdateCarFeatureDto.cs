using System.ComponentModel.DataAnnotations;

namespace CarRental.Application.DTOs;

public sealed record UpdateCarFeatureDto(
    [Required, StringLength(200, MinimumLength = 1)]
    string Name,

    [StringLength(1000)]
    string? Description = null);
