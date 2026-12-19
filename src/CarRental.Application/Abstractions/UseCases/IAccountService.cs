using CarRental.Application.DTOs;

namespace CarRental.Application.Abstractions.UseCases;

public interface IAccountService
{
    Task<AuthResponseDto> ChangePasswordAsync(
        Guid userId,
        ChangePasswordDto dto,
        CancellationToken cancellationToken = default);

    Task<AuthResponseDto> ChangeEmailAsync(
        Guid userId,
        ChangeEmailDto dto,
        CancellationToken cancellationToken = default);
}
