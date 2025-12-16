using CreditoService.Api.Models;

namespace CreditoService.Api.Services;

public interface ICreditoMessagingService
{
    Task PublishCreditosAsync(IEnumerable<CreditoDto> creditos, CancellationToken cancellationToken = default);
    Task PublishConsultaEventoAsync(string tipoConsulta, string identificador, CancellationToken cancellationToken = default);
}


