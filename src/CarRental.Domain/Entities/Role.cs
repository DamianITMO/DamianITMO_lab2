using CarRental.Domain.Enums;

namespace CarRental.Domain.Entities;

public class Role
{
    private readonly List<User> _users = new();

    public Guid Id { get; private set; }

    public UserRole Name { get; private set; }

    public IReadOnlyCollection<User> Users => _users.AsReadOnly();

    public Role(Guid id, UserRole name)
    {
        Id = id;
        Name = name;
    }

    private Role() { }
}
