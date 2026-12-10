using MediatR;
using Microsoft.Extensions.DependencyInjection;
using CalvertKS700.Core.Import.CSV;
using CalvertKS700.Core.Import.Forensics;
using CalvertKS700.Core.Persistence.SQLite;
using CalvertKS700.Core.Common.Interfaces;
using CalvertKS700.Application.UseCases.Project;
using CalvertKS700.Application.UseCases.Survey;
using CalvertKS700.Application.UseCases.Import;
using Serilog;

namespace CalvertKS700.Application;

/// <summary>
/// Extension methods for registering Application layer services
/// </summary>
public static class DependencyInjection
{
    /// <summary>
    /// Adds Application layer services to the DI container
    /// </summary>
    public static IServiceCollection AddApplication(this IServiceCollection services, string connectionString)
    {
        // MediatR
        services.AddMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssembly(typeof(DependencyInjection).Assembly);
        });

        // Core services
        services.AddSingleton<CsvImportService>();
        services.AddSingleton<ForensicValidator>();

        // Database context
        services.AddScoped<SQLiteDbContext>(sp => new SQLiteDbContext(connectionString));

        // Repositories
        services.AddScoped<ISampleRepository, EfSampleRepository>();

        // Logging
        services.AddSingleton(sp => Log.Logger);

        // Command/Query handlers are auto-registered via MediatR

        return services;
    }
}