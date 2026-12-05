using CarRental.Application.Abstractions.Repositories;
using CarRental.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CarRental.Infrastructure.Persistence.Repositories;

public class RentalContractRepository : IRentalContractRepository
{
    private readonly ApplicationDbContext _context;

    public RentalContractRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public Task<RentalContract?> GetByRentalRequestIdAsync(
        Guid rentalRequestId,
        CancellationToken cancellationToken = default) =>
        _context.RentalContracts
            .Include(contract => contract.RentalRequest)
            .FirstOrDefaultAsync(contract => contract.RentalRequestId == rentalRequestId, cancellationToken);

    public Task<RentalContract?> GetByIdWithDetailsAsync(Guid id, CancellationToken cancellationToken = default) =>
        _context.RentalContracts
            .Include(contract => contract.RentalRequest)
            .ThenInclude(request => request.Car)
            .Include(contract => contract.RentalRequest)
            .ThenInclude(request => request.User)
            .FirstOrDefaultAsync(contract => contract.Id == id, cancellationToken);

    public void Add(RentalContract contract)
    {
        _context.RentalContracts.Add(contract);
    }

    public void Update(RentalContract contract)
    {
        _context.RentalContracts.Update(contract);
    }
}
