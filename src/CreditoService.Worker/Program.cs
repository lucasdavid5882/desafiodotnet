using CreditoService.Domain;
using CreditoService.Infrastructure;
using CreditoService.Worker;
using Microsoft.EntityFrameworkCore;

// Habilitar legacy timestamp behavior para aceitar DateTime sem timezone (vindo do JSON)
AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);

IHost host = Host.CreateDefaultBuilder(args)
    .ConfigureServices((context, services) =>
    {
        var configuration = context.Configuration;

        services.AddDbContext<CreditoDbContext>(options =>
        {
            var connectionString = configuration.GetConnectionString("CreditoDatabase") ??
                                   "Host=localhost;Port=5432;Database=credito_db;Username=postgres;Password=postgres";
            options.UseNpgsql(connectionString);
        });

        services.AddScoped<ICreditoRepository, CreditoRepository>();

        services.AddHostedService<CreditoIntegrationWorker>();
    })
    .ConfigureLogging(logging =>
    {
        logging.AddConsole();
        logging.SetMinimumLevel(LogLevel.Information);
    })
    .Build();

await host.RunAsync();


