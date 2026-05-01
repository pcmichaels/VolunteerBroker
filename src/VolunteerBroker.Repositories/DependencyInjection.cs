using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using VolunteerBroker.Repositories.Abstractions;
using VolunteerBroker.Repositories.Contracts;
using VolunteerBroker.Repositories.Infrastructure;
using VolunteerBroker.Repositories.Models;
using VolunteerBroker.Repositories.Repositories;

namespace VolunteerBroker.Repositories;

public static class DependencyInjection
{
    public static IServiceCollection AddVolunteerBrokerRepositories(
        this IServiceCollection services,
        Action<SqliteRepositoryOptions>? configure = null)
    {
        services.AddOptions<SqliteRepositoryOptions>();
        if (configure is not null)
        {
            services.Configure(configure);
        }

        services.TryAddSingleton<ISqliteConnectionFactory, SqliteConnectionFactory>();
        services.TryAddSingleton<SqliteSchemaInitializer>();

        services.TryAddScoped<IVolunteerRepository, VolunteerRepository>();
        services.TryAddScoped<IOrganisationRepository, OrganisationRepository>();
        services.TryAddScoped<IServiceRequestRepository, ServiceRequestRepository>();
        services.TryAddScoped<IJobRepository, JobRepository>();
        services.TryAddScoped<IJobCommitmentRepository, JobCommitmentRepository>();
        services.TryAddScoped<ISkillOfferRepository, SkillOfferRepository>();
        services.TryAddScoped<IVolunteeringActivityRepository, VolunteeringActivityRepository>();
        services.TryAddScoped<IRequestMatchRepository, RequestMatchRepository>();
        services.TryAddScoped<IHourLedgerRepository, HourLedgerRepository>();

        return services;
    }

    public static async Task InitializeVolunteerBrokerSqliteAsync(
        this IServiceProvider provider,
        CancellationToken cancellationToken = default)
    {
        var initializer = provider.GetRequiredService<SqliteSchemaInitializer>();
        var options = provider.GetRequiredService<IOptions<SqliteRepositoryOptions>>().Value;

        var migrationsPath = ResolveMigrationsPath(options.MigrationsPath);
        await initializer.EnsureMigratedAsync(migrationsPath, cancellationToken);
    }

    private static string ResolveMigrationsPath(string relativePath)
    {
        var roots = new[]
        {
            AppContext.BaseDirectory,
            Directory.GetCurrentDirectory(),
        };

        foreach (var root in roots)
        {
            var current = new DirectoryInfo(root);
            while (current is not null)
            {
                var candidate = Path.GetFullPath(relativePath, current.FullName);
                if (Directory.Exists(candidate))
                {
                    return candidate;
                }

                current = current.Parent;
            }
        }

        throw new DirectoryNotFoundException($"Could not resolve SQLite migrations path: {relativePath}");
    }
}
