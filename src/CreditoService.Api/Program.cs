using CreditoService.Api.Services;
using CreditoService.Domain;
using CreditoService.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Confluent.Kafka;

// Habilitar legacy timestamp behavior para aceitar DateTime sem timezone (vindo do JSON)
AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);

var builder = WebApplication.CreateBuilder(args);

// Configuration
var configuration = builder.Configuration;

// DbContext
builder.Services.AddDbContext<CreditoDbContext>(options =>
{
    var connectionString = configuration.GetConnectionString("CreditoDatabase") ??
                           "Host=localhost;Port=5432;Database=credito_db;Username=postgres;Password=postgres";
    options.UseNpgsql(connectionString);
});

// Repositories
builder.Services.AddScoped<ICreditoRepository, CreditoRepository>();

// Kafka producer (Singleton)
builder.Services.AddSingleton<IProducer<string, string>>(sp =>
{
    var logger = sp.GetRequiredService<ILogger<Program>>();
    var bootstrapServers = configuration["Kafka:BootstrapServers"] ?? "kafka:9092";
    var config = new ProducerConfig
    {
        BootstrapServers = bootstrapServers,
        Acks = Acks.Leader,
        RetryBackoffMs = 1000,
        MessageSendMaxRetries = 3
    };
    
    var producer = new ProducerBuilder<string, string>(config)
        .SetErrorHandler((_, e) => logger.LogError("Erro no Kafka producer: {Reason}", e.Reason))
        .Build();
    
    logger.LogInformation("Kafka producer configurado para: {BootstrapServers}", bootstrapServers);
    return producer;
});

// Messaging
builder.Services.AddScoped<ICreditoMessagingService, KafkaCreditoMessagingService>();

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// Garantir criação do banco/tabela com retry simples (DB pode demorar a subir no Docker)
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<CreditoDbContext>();
    var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>()
        .CreateLogger("Startup");

    const int maxRetries = 5;
    var delay = TimeSpan.FromSeconds(5);

    for (var attempt = 1; attempt <= maxRetries; attempt++)
    {
        try
        {
            // Para o desafio é suficiente criar o schema a partir do modelo,
            // sem depender de migrations geradas em tempo de desenvolvimento.
            db.Database.EnsureCreated();
            break;
        }
        catch (Exception ex)
        {
            if (attempt == maxRetries)
            {
                logger.LogError(ex, "Falha ao aplicar migrations após {Attempts} tentativas", attempt);
                throw;
            }

            logger.LogWarning(ex, "Erro ao conectar no banco, tentativa {Attempt}/{MaxAttempts}. Aguardando {Delay}...", attempt, maxRetries, delay);
            Thread.Sleep(delay);
        }
    }
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseRouting();

app.MapControllers();

// Health endpoints
app.MapGet("/self", () => Results.Ok(new { status = "ok" }));
app.MapGet("/ready", () => Results.Ok(new { status = "ready" }));

app.Run();


