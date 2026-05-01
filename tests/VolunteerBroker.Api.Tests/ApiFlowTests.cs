using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using VolunteerBroker.Domain.Models;
using VolunteerBroker.Repositories.Abstractions;
using VolunteerBroker.Repositories.Infrastructure;
using VolunteerBroker.Repositories.Models;
using VolunteerBroker.Repositories.Repositories;

namespace VolunteerBroker.Api.Tests;

public sealed class ApiFlowTests : IAsyncLifetime
{
    private readonly string _dbPath = Path.Combine(Path.GetTempPath(), $"volunteer-broker-api-{Guid.NewGuid():N}.db");
    private WebApplicationFactory<Program>? _factory;

    public Task InitializeAsync()
    {
        var migrationsPath = ResolveMigrationsPath();

        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.ConfigureAppConfiguration((_, config) =>
            {
                config.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    [$"{SqliteRepositoryOptions.SectionName}:ConnectionString"] = $"Data Source={_dbPath}",
                    [$"{SqliteRepositoryOptions.SectionName}:MigrationsPath"] = migrationsPath,
                    ["Cors:AllowedOrigins:0"] = "http://localhost:5173"
                });
            });
        });

        return Task.CompletedTask;
    }

    public async Task DisposeAsync()
    {
        _factory?.Dispose();

        if (File.Exists(_dbPath))
        {
            for (var attempt = 0; attempt < 5; attempt++)
            {
                try
                {
                    File.Delete(_dbPath);
                    break;
                }
                catch (IOException) when (attempt < 4)
                {
                    await Task.Delay(100);
                }
                catch (IOException)
                {
                    break;
                }
            }
        }
    }

    [Fact]
    public async Task PostRequestThenList_ReturnsCreatedEntity()
    {
        using var client = _factory!.CreateClient();

        var createResponse = await client.PostAsJsonAsync("/api/requests", new
        {
            organisationId = (Guid?)null,
            requesterName = "Sam Carter",
            requesterContact = "sam@example.test",
            beneficiaryName = "Eva Carter",
            serviceType = "Shopping support",
            description = "Weekly grocery support required",
            hoursRequestedPerWeek = 2.5m
        });

        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

        var listResponse = await client.GetAsync("/api/requests");
        listResponse.EnsureSuccessStatusCode();
        var items = await listResponse.Content.ReadFromJsonAsync<List<ServiceRequestResponse>>();
        Assert.NotNull(items);
        Assert.Contains(items, x => x.RequesterName == "Sam Carter" && x.BeneficiaryName == "Eva Carter");
    }

    [Fact]
    public async Task InvalidRequestPayload_ReturnsValidationProblem()
    {
        using var client = _factory!.CreateClient();
        var response = await client.PostAsJsonAsync("/api/requests", new
        {
            organisationId = (Guid?)null,
            requesterName = "",
            requesterContact = "",
            beneficiaryName = "",
            serviceType = "",
            description = "",
            hoursRequestedPerWeek = 0m
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task OrganisationRequestWithoutActorHeader_ReturnsUnauthorized()
    {
        using var client = _factory!.CreateClient();
        var response = await client.PostAsJsonAsync($"/api/organisations/{Guid.NewGuid()}/requests", new
        {
            organisationId = (Guid?)null,
            requesterName = "Requester",
            requesterContact = "contact@test",
            beneficiaryName = "Beneficiary",
            serviceType = "Gardening",
            description = "Help needed",
            hoursRequestedPerWeek = 2m
        });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task MatchWorkflow_ReturnsCreatedAndUpdatesOrganisationHourReport()
    {
        using var client = _factory!.CreateClient();
        var fixture = await SeedMatchFixtureAsync();

        var message = new HttpRequestMessage(HttpMethod.Post, $"/api/requests/{fixture.RequestId}/matches")
        {
            Content = JsonContent.Create(new
            {
                serviceRequestId = fixture.RequestId,
                skillOfferId = fixture.OfferId,
            })
        };
        message.Headers.Add("X-Organisation-Id", fixture.OrganisationId.ToString());

        var matchResponse = await client.SendAsync(message);
        Assert.Equal(HttpStatusCode.Created, matchResponse.StatusCode);

        var reportResponse = await client.GetAsync($"/api/hours/organisations/{fixture.OrganisationId}/requests");
        reportResponse.EnsureSuccessStatusCode();
        var report = await reportResponse.Content.ReadFromJsonAsync<List<RequestHourReportResponse>>();

        Assert.NotNull(report);
        var entry = Assert.Single(report, x => x.ServiceRequestId == fixture.RequestId);
        Assert.Equal(1, entry.MatchCount);
        Assert.Equal(3m, entry.OfferedHours);
    }

    [Fact]
    public async Task OrganisationJobCreateAndList_WithActorHeader_ReturnsCreatedAndVisible()
    {
        using var client = _factory!.CreateClient();
        var organisationId = await SeedOrganisationOnlyAsync();

        var createMessage = new HttpRequestMessage(HttpMethod.Post, $"/api/organisations/{organisationId}/jobs")
        {
            Content = JsonContent.Create(new
            {
                requestorName = "Org One",
                requestorContact = "jobs@org.test",
                legacyServiceRequestId = (Guid?)null,
                title = "Neighbourhood garden clean-up",
                description = "Lead a small volunteer crew.",
                hoursPerWeek = 4m,
                taskDefinition = (string?)null,
                startUtc = DateTime.UtcNow.AddDays(-1),
                endUtc = DateTime.UtcNow.AddDays(30),
                status = "Open"
            })
        };
        createMessage.Headers.Add("X-Organisation-Id", organisationId.ToString());

        var createResponse = await client.SendAsync(createMessage);
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

        var listMessage = new HttpRequestMessage(HttpMethod.Get, $"/api/organisations/{organisationId}/jobs");
        listMessage.Headers.Add("X-Organisation-Id", organisationId.ToString());

        var listResponse = await client.SendAsync(listMessage);
        listResponse.EnsureSuccessStatusCode();
        var jobs = await listResponse.Content.ReadFromJsonAsync<List<JobResponse>>();

        Assert.NotNull(jobs);
        Assert.Contains(jobs, x => x.Title == "Neighbourhood garden clean-up");
    }

    [Fact]
    public async Task JobBoardAndElectionFlow_ReturnsAvailableAndCreatesElection()
    {
        using var client = _factory!.CreateClient();
        var fixture = await SeedJobFixtureAsync();

        var available = await client.GetFromJsonAsync<List<JobResponse>>("/api/jobs/available");
        Assert.NotNull(available);
        Assert.Contains(available, x => x.Id == fixture.JobId);

        var electionMessage = new HttpRequestMessage(HttpMethod.Post, $"/api/jobs/{fixture.JobId}/elections")
        {
            Content = JsonContent.Create(new
            {
                volunteerId = fixture.VolunteerId,
                electionType = "Partial",
                committedHoursPerWeek = 2m,
                committedTaskScope = "Weekend only"
            })
        };
        electionMessage.Headers.Add("X-Volunteer-Id", fixture.VolunteerId.ToString());

        var electionResponse = await client.SendAsync(electionMessage);
        Assert.Equal(HttpStatusCode.Created, electionResponse.StatusCode);
    }

    [Fact]
    public async Task CompletedJobsSummary_RequiresVolunteerActorHeader()
    {
        using var client = _factory!.CreateClient();
        var fixture = await SeedCompletedCommitmentFixtureAsync();

        var unauthorized = await client.GetAsync($"/api/volunteers/{fixture.VolunteerId}/jobs/completed");
        Assert.Equal(HttpStatusCode.Unauthorized, unauthorized.StatusCode);

        var authorizedMessage = new HttpRequestMessage(HttpMethod.Get, $"/api/volunteers/{fixture.VolunteerId}/jobs/completed");
        authorizedMessage.Headers.Add("X-Volunteer-Id", fixture.VolunteerId.ToString());
        var authorized = await client.SendAsync(authorizedMessage);
        authorized.EnsureSuccessStatusCode();

        var summary = await authorized.Content.ReadFromJsonAsync<List<CompletedJobResponse>>();
        Assert.NotNull(summary);
        Assert.Contains(summary, x => x.JobId == fixture.JobId);
    }

    private async Task<(Guid OrganisationId, Guid RequestId, Guid OfferId)> SeedMatchFixtureAsync()
    {
        var options = Options.Create(new SqliteRepositoryOptions { ConnectionString = $"Data Source={_dbPath}" });
        ISqliteConnectionFactory factory = new SqliteConnectionFactory(options);

        var organisationId = Guid.NewGuid();
        var volunteerId = Guid.NewGuid();
        var offerId = Guid.NewGuid();
        var requestId = Guid.NewGuid();

        var organisationRepository = new OrganisationRepository(factory);
        await organisationRepository.CreateAsync(new Organisation
        {
            Id = organisationId,
            Name = "Org One",
            ContactEmail = "org@test",
            ContactPhone = "+1",
            ServiceArea = "City",
            CreatedUtc = DateTime.UtcNow,
        });

        var volunteerRepository = new VolunteerRepository(factory);
        await volunteerRepository.CreateAsync(new Volunteer
        {
            Id = volunteerId,
            DisplayName = "Vol One",
            Email = "vol@test",
            Phone = "+2",
            HomeLocation = "Town",
            CreatedUtc = DateTime.UtcNow,
        });

        var offerRepository = new SkillOfferRepository(factory);
        await offerRepository.CreateAsync(new SkillOffer
        {
            Id = offerId,
            VolunteerId = volunteerId,
            ServiceType = "Gardening",
            HoursAvailablePerWeek = 3m,
            Notes = "Can do weekends",
            IsActive = true,
            CreatedUtc = DateTime.UtcNow,
            UpdatedUtc = DateTime.UtcNow,
        });

        var requestRepository = new ServiceRequestRepository(factory);
        await requestRepository.CreateAsync(new ServiceRequest
        {
            Id = requestId,
            OrganisationId = organisationId,
            RequesterName = "Requester",
            RequesterContact = "contact@test",
            BeneficiaryName = "Beneficiary",
            ServiceType = "Gardening",
            Description = "Weekly",
            HoursRequestedPerWeek = 4m,
            Status = "Open",
            CreatedUtc = DateTime.UtcNow,
        });

        return (organisationId, requestId, offerId);
    }

    private async Task<Guid> SeedOrganisationOnlyAsync()
    {
        var options = Options.Create(new SqliteRepositoryOptions { ConnectionString = $"Data Source={_dbPath}" });
        ISqliteConnectionFactory factory = new SqliteConnectionFactory(options);

        var organisationId = Guid.NewGuid();
        var organisationRepository = new OrganisationRepository(factory);
        await organisationRepository.CreateAsync(new Organisation
        {
            Id = organisationId,
            Name = "Org One",
            ContactEmail = "org@test",
            ContactPhone = "+1",
            ServiceArea = "City",
            CreatedUtc = DateTime.UtcNow,
        });

        return organisationId;
    }

    private async Task<(Guid OrganisationId, Guid VolunteerId, Guid JobId)> SeedJobFixtureAsync()
    {
        var options = Options.Create(new SqliteRepositoryOptions { ConnectionString = $"Data Source={_dbPath}" });
        ISqliteConnectionFactory factory = new SqliteConnectionFactory(options);

        var organisationId = Guid.NewGuid();
        var volunteerId = Guid.NewGuid();
        var jobId = Guid.NewGuid();

        var organisationRepository = new OrganisationRepository(factory);
        await organisationRepository.CreateAsync(new Organisation
        {
            Id = organisationId,
            Name = "Org One",
            ContactEmail = "org@test",
            ContactPhone = "+1",
            ServiceArea = "City",
            CreatedUtc = DateTime.UtcNow,
        });

        var volunteerRepository = new VolunteerRepository(factory);
        await volunteerRepository.CreateAsync(new Volunteer
        {
            Id = volunteerId,
            DisplayName = "Vol One",
            Email = "vol@test",
            Phone = "+2",
            HomeLocation = "Town",
            CreatedUtc = DateTime.UtcNow,
        });

        var jobRepository = new JobRepository(factory);
        await jobRepository.CreateAsync(new Job
        {
            Id = jobId,
            RequestorType = "Organisation",
            RequestorName = "Org One",
            RequestorContact = "jobs@org.test",
            OrganisationId = organisationId,
            LegacyServiceRequestId = null,
            Title = "Meal delivery support",
            Description = "Deliver meals to residents",
            HoursPerWeek = 4m,
            TaskDefinition = null,
            StartUtc = DateTime.UtcNow.AddDays(-1),
            EndUtc = DateTime.UtcNow.AddDays(30),
            Status = "Open",
            CreatedUtc = DateTime.UtcNow,
        });

        return (organisationId, volunteerId, jobId);
    }

    private async Task<(Guid VolunteerId, Guid JobId)> SeedCompletedCommitmentFixtureAsync()
    {
        var fixture = await SeedJobFixtureAsync();
        var options = Options.Create(new SqliteRepositoryOptions { ConnectionString = $"Data Source={_dbPath}" });
        ISqliteConnectionFactory factory = new SqliteConnectionFactory(options);
        var commitmentRepository = new JobCommitmentRepository(factory);

        await commitmentRepository.CreateAsync(new JobCommitment
        {
            Id = Guid.NewGuid(),
            JobId = fixture.JobId,
            VolunteerId = fixture.VolunteerId,
            ElectionType = "Whole",
            CommittedHoursPerWeek = null,
            CommittedTaskScope = null,
            Status = "Completed",
            CreatedUtc = DateTime.UtcNow,
        });

        return (fixture.VolunteerId, fixture.JobId);
    }

    private static string ResolveMigrationsPath()
    {
        var current = new DirectoryInfo(AppContext.BaseDirectory);
        while (current is not null)
        {
            var candidate = Path.Combine(current.FullName, "data", "sqlite", "migrations");
            if (Directory.Exists(candidate))
            {
                return candidate;
            }

            current = current.Parent;
        }

        throw new DirectoryNotFoundException("Could not resolve data/sqlite/migrations for API tests.");
    }

    private sealed class ServiceRequestResponse
    {
        public string RequesterName { get; set; } = string.Empty;

        public string BeneficiaryName { get; set; } = string.Empty;
    }

    private sealed class RequestHourReportResponse
    {
        public Guid ServiceRequestId { get; set; }

        public int MatchCount { get; set; }

        public decimal OfferedHours { get; set; }
    }

    private sealed class JobResponse
    {
        public Guid Id { get; set; }

        public string Title { get; set; } = string.Empty;
    }

    private sealed class CompletedJobResponse
    {
        public Guid JobId { get; set; }
    }
}
