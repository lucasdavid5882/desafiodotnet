using CreditoService.Domain;
using Microsoft.EntityFrameworkCore;

namespace CreditoService.Infrastructure;

public class CreditoRepository : ICreditoRepository
{
    private readonly CreditoDbContext _context;

    public CreditoRepository(CreditoDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(Credito credito, CancellationToken cancellationToken = default)
    {
        await _context.Creditos.AddAsync(credito, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Credito>> GetByNumeroNfseAsync(string numeroNfse, CancellationToken cancellationToken = default)
    {
        return await _context.Creditos
            .Where(c => c.NumeroNfse == numeroNfse)
            .AsNoTracking()
            .ToListAsync(cancellationToken);
    }

    public async Task<Credito?> GetByNumeroCreditoAsync(string numeroCredito, CancellationToken cancellationToken = default)
    {
        return await _context.Creditos
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.NumeroCredito == numeroCredito, cancellationToken);
    }
}


