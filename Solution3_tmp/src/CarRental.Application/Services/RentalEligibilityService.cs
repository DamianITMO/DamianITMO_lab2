using CarRental.Application.Abstractions.UseCases;
using CarRental.Domain.Entities;
using CarRental.Domain.Enums;
using CarRental.Domain.Exceptions;

namespace CarRental.Application.Services;

public class RentalEligibilityService : IRentalEligibilityService
{
    public void EnsureEligible(User user, CarCategory category)
    {
        (int minAge, int minExperience) = category switch
        {
            CarCategory.Economy => (18, 1),
            CarCategory.Standard => (21, 2),
            CarCategory.Premium => (25, 3),
            CarCategory.Sport => (25, 5),
            _ => throw new ArgumentOutOfRangeException(nameof(category), category, "Unknown car category."),
        };

        if (user.AgeInYears < minAge)
            throw new UserNotEligibleException(user.Id, $"Minimum age for {category} is {minAge}.");

        if (user.DrivingExperienceYears < minExperience)
            throw new InsufficientDriverExperienceException(category, minExperience, user.DrivingExperienceYears);
    }
}
