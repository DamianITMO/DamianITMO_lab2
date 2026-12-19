using System.ComponentModel.DataAnnotations;

namespace CarRental.Application.DTOs;

public sealed record ChangePasswordDto(
    [Required]
    string CurrentPassword,

    [Required, StringLength(100, MinimumLength = 6)]
    string NewPassword);
