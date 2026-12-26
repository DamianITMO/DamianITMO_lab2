namespace CarRental.Domain.Exceptions;

public sealed class DuplicateEmailException : DomainException
{
    public override int StatusCode => 409;

    public DuplicateEmailException(string email)
        : base($"Пользователь с email '{email}' уже существует в системе.") { }
}
