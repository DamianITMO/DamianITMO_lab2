using System.ComponentModel.DataAnnotations;

namespace CarRental.Application.DTOs;

public class UpdateFineMultiplierDto
{
    [Range(1.0, 2.0, ErrorMessage = "Fine multiplier must be between 1 and 2.")]
    public decimal Multiplier { get; set; }
}
