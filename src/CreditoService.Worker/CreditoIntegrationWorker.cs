using System.Text.Json;
using Confluent.Kafka;
using CreditoService.Api.Models;
using CreditoService.Domain;
using CreditoService.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CreditoService.Worker;

public class CreditoIntegrationWorker : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly IConfiguration _configuration;
    private readonly ILogger<CreditoIntegrationWorker> _logger;
    private const string IntegrarTopicName = "integrar-credito-constituido-entry";

    public CreditoIntegrationWorker(
        IServiceProvider serviceProvider, 
        IConfiguration configuration,
        ILogger<CreditoIntegrationWorker> logger)
    {
        _serviceProvider = serviceProvider;
        _configuration = configuration;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Garantir que o banco está criado antes de começar a consumir
        await EnsureDatabaseCreatedAsync(stoppingToken);

        var bootstrapServers = _configuration["Kafka:BootstrapServers"] ?? "kafka:9092";

        var config = new ConsumerConfig
        {
            BootstrapServers = bootstrapServers,
            GroupId = "credito-integration-worker",
            AutoOffsetReset = AutoOffsetReset.Earliest,
            EnableAutoCommit = false
        };

        using var consumer = new ConsumerBuilder<string, string>(config)
            .SetErrorHandler((_, e) => _logger.LogError("Erro no Kafka consumer: {Reason}", e.Reason))
            .Build();

        consumer.Subscribe(IntegrarTopicName);
        _logger.LogInformation("Worker iniciado. Consumindo do tópico: {Topic}", IntegrarTopicName);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                // Consume com timeout de 1 segundo para não bloquear indefinidamente
                var cr = consumer.Consume(TimeSpan.FromSeconds(1));
                
                if (cr?.Message?.Value != null)
                {
                    _logger.LogInformation("Mensagem recebida. Processando crédito: {NumeroCredito}", 
                        JsonSerializer.Deserialize<CreditoDto>(cr.Message.Value)?.NumeroCredito ?? "desconhecido");

                    var dto = JsonSerializer.Deserialize<CreditoDto>(cr.Message.Value);
                    if (dto is not null)
                    {
                        try
                        {
                            await ProcessMessageAsync(dto, stoppingToken);
                            consumer.Commit(cr);
                            _logger.LogInformation("Crédito processado com sucesso: {NumeroCredito}", dto.NumeroCredito);
                        }
                        catch (Exception ex)
                        {
                            _logger.LogError(ex, "Erro ao processar crédito {NumeroCredito}. Mensagem NÃO será commitada para reprocessamento", dto.NumeroCredito);
                            // Não faz commit para que a mensagem seja reprocessada
                        }
                    }
                    else
                    {
                        _logger.LogWarning("Falha ao deserializar mensagem do Kafka");
                        consumer.Commit(cr); // Commit mesmo assim para não reprocessar mensagem inválida
                    }
                }
            }
            catch (ConsumeException ex)
            {
                _logger.LogWarning(ex, "Erro ao consumir mensagem do Kafka: {Error}", ex.Error.Reason);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erro inesperado ao processar mensagem");
            }

            await Task.Delay(500, stoppingToken);
        }

        _logger.LogInformation("Worker finalizando...");
    }

    private async Task EnsureDatabaseCreatedAsync(CancellationToken cancellationToken)
    {
        const int maxRetries = 10;
        var delay = TimeSpan.FromSeconds(3);

        for (var attempt = 1; attempt <= maxRetries; attempt++)
        {
            try
            {
                using var scope = _serviceProvider.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<CreditoDbContext>();
                await db.Database.EnsureCreatedAsync(cancellationToken);
                _logger.LogInformation("Banco de dados verificado/criado com sucesso");
                return;
            }
            catch (Exception ex)
            {
                if (attempt == maxRetries)
                {
                    _logger.LogError(ex, "Falha ao garantir criação do banco após {Attempts} tentativas", attempt);
                    throw;
                }

                _logger.LogWarning(ex, "Erro ao conectar no banco, tentativa {Attempt}/{MaxAttempts}. Aguardando {Delay}...", 
                    attempt, maxRetries, delay);
                await Task.Delay(delay, cancellationToken);
            }
        }
    }

    private async Task ProcessMessageAsync(CreditoDto dto, CancellationToken cancellationToken)
    {
        try
        {
            using var scope = _serviceProvider.CreateScope();
            var repository = scope.ServiceProvider.GetRequiredService<ICreditoRepository>();

            var entity = new Credito
            {
                NumeroCredito = dto.NumeroCredito,
                NumeroNfse = dto.NumeroNfse,
                DataConstituicao = dto.DataConstituicao,
                ValorIssqn = dto.ValorIssqn,
                TipoCredito = dto.TipoCredito,
                SimplesNacional = string.Equals(dto.SimplesNacional, "Sim", StringComparison.OrdinalIgnoreCase),
                Aliquota = dto.Aliquota,
                ValorFaturado = dto.ValorFaturado,
                ValorDeducao = dto.ValorDeducao,
                BaseCalculo = dto.BaseCalculo
            };

            // Inserção individual (sem bulk)
            await repository.AddAsync(entity, cancellationToken);
            _logger.LogInformation("Crédito {NumeroCredito} inserido no banco com sucesso", dto.NumeroCredito);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao inserir crédito {NumeroCredito} no banco: {Message}", 
                dto.NumeroCredito, ex.Message);
            throw; // Re-throw para que o commit não aconteça e a mensagem seja reprocessada
        }
    }
}


