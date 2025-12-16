using System.Text.Json;
using Confluent.Kafka;
using CreditoService.Api.Models;
using Microsoft.Extensions.Logging;

namespace CreditoService.Api.Services;

public class KafkaCreditoMessagingService : ICreditoMessagingService
{
    private readonly IProducer<string, string> _producer;
    private readonly ILogger<KafkaCreditoMessagingService> _logger;
    private const string IntegrarTopicName = "integrar-credito-constituido-entry";
    private const string ConsultaTopicName = "consulta-credito-entry";

    public KafkaCreditoMessagingService(IProducer<string, string> producer, ILogger<KafkaCreditoMessagingService> logger)
    {
        _producer = producer;
        _logger = logger;
    }

    public async Task PublishCreditosAsync(IEnumerable<CreditoDto> creditos, CancellationToken cancellationToken = default)
    {
        var creditosList = creditos.ToList();
        _logger.LogInformation("Publicando {Count} crédito(s) no tópico {Topic}", creditosList.Count, IntegrarTopicName);

        foreach (var credito in creditosList)
        {
            try
            {
                var payload = JsonSerializer.Serialize(credito);
                var message = new Message<string, string>
                {
                    Key = credito.NumeroCredito,
                    Value = payload
                };

                var result = await _producer.ProduceAsync(IntegrarTopicName, message, cancellationToken);
                _logger.LogInformation("Crédito {NumeroCredito} publicado com sucesso no offset {Offset}", 
                    credito.NumeroCredito, result.Offset);
            }
            catch (ProduceException<string, string> ex)
            {
                _logger.LogError(ex, "Erro ao publicar crédito {NumeroCredito}: {Error}", 
                    credito.NumeroCredito, ex.Error.Reason);
                throw;
            }
        }

        _logger.LogInformation("Todos os créditos foram publicados");
    }

    public async Task PublishConsultaEventoAsync(string tipoConsulta, string identificador, CancellationToken cancellationToken = default)
    {
        var payload = JsonSerializer.Serialize(new
        {
            tipoConsulta,
            identificador,
            dataHora = DateTime.UtcNow
        });

        var message = new Message<string, string>
        {
            Key = identificador,
            Value = payload
        };

        await _producer.ProduceAsync(ConsultaTopicName, message, cancellationToken);
    }
}


