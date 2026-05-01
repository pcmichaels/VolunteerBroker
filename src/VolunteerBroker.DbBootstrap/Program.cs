using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using VolunteerBroker.Repositories;
using VolunteerBroker.Repositories.Models;

var configuration = new ConfigurationBuilder()
    .SetBasePath(Directory.GetCurrentDirectory())
    .AddJsonFile("src/VolunteerBroker.Api/appsettings.json", optional: false)
    .AddJsonFile("src/VolunteerBroker.Api/appsettings.Development.json", optional: true)
    .AddEnvironmentVariables()
    .Build();

var services = new ServiceCollection();
services.Configure<SqliteRepositoryOptions>(configuration.GetSection(SqliteRepositoryOptions.SectionName));
services.AddVolunteerBrokerRepositories();

using var serviceProvider = services.BuildServiceProvider();
await serviceProvider.InitializeVolunteerBrokerSqliteAsync();

Console.WriteLine("SQLite schema migrations applied successfully.");
