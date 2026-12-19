using System.ComponentModel.DataAnnotations;

namespace CarRental.Application.DTOs;

public sealed record UpdateCarNameDto(
    [Required, StringLength(8, MinimumLength = 1, ErrorMessage = "Make must be between 1 and 8 characters.")]
    string Make,

    [Required, StringLength(8, MinimumLength = 1, ErrorMessage = "Model must be between 1 and 8 characters.")]
    string Model);
