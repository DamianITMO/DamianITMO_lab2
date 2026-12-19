using System.ComponentModel.DataAnnotations;

namespace CarRental.Application.DTOs;

public sealed record ChangeEmailDto(
    [Required]
    string CurrentPassword,

    [Required, EmailAddress, StringLength(256)]
    string NewEmail);
