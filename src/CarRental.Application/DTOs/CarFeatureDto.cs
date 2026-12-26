namespace CarRental.Application.DTOs;

public sealed record CarFeatureDto(
    Guid Id,
    Guid CarId,
    string Name,
    string? Description,
    bool IsDeleted,
    DateTime? DeletedAt,
    DateTime CreatedAt);

public sealed record CreateCarFeatureDto(
    Guid CarId,
    string Name,
    string? Description = null);

public sealed record UpdateCarFeatureDto(
    string Name,
    string? Description = null);
