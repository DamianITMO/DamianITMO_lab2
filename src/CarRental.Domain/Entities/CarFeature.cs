namespace CarRental.Domain.Entities;

/// <summary>
/// Небольшая сущность «особенность/опция автомобиля» с поддержкой soft delete.
/// </summary>
public class CarFeature
{
    public Guid Id { get; private set; }

    public Guid CarId { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public string? Description { get; private set; }

    /// <summary>
    /// true — сущность помечена как удалённая (soft delete).
    /// </summary>
    public bool IsDeleted { get; private set; }

    /// <summary>
    /// Когда была выполнена soft-delete операция (UTC).
    /// </summary>
    public DateTime? DeletedAt { get; private set; }

    public DateTime CreatedAt { get; private set; }

    public CarFeature(Guid id, Guid carId, string name, string? description = null)
    {
        if (id == Guid.Empty)
            throw new ArgumentException("Id must not be empty.", nameof(id));

        if (carId == Guid.Empty)
            throw new ArgumentException("Car id must not be empty.", nameof(carId));

        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Name must not be empty.", nameof(name));

        Id = id;
        CarId = carId;
        Name = name.Trim();
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        IsDeleted = false;
        DeletedAt = null;
        CreatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Soft delete: помечает сущность как удалённую без физического удаления из БД.
    /// </summary>
    public void SoftDelete()
    {
        if (IsDeleted)
            throw new InvalidOperationException("Car feature is already deleted.");

        IsDeleted = true;
        DeletedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Восстановление после soft delete.
    /// </summary>
    public void Restore()
    {
        if (!IsDeleted)
            throw new InvalidOperationException("Car feature is not deleted.");

        IsDeleted = false;
        DeletedAt = null;
    }

    /// <summary>
    /// Обновление названия и описания (нельзя менять удалённую сущность).
    /// </summary>
    public void Update(string name, string? description = null)
    {
        if (IsDeleted)
            throw new InvalidOperationException("Cannot update a deleted car feature.");

        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Name must not be empty.", nameof(name));

        Name = name.Trim();
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
    }

    // Для EF Core
    private CarFeature() { }
}
