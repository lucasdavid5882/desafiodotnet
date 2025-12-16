namespace CreditoService.Domain;

public interface ICreditoRepository
{
    Task AddAsync(Credito credito, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Credito>> GetByNumeroNfseAsync(string numeroNfse, CancellationToken cancellationToken = default);
    Task<Credito?> GetByNumeroCreditoAsync(string numeroCredito, CancellationToken cancellationToken = default);
}


