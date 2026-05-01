using VolunteerBroker.Domain.Models;
using VolunteerBroker.Repositories.Repositories;
using VolunteerBroker.Repositories.Tests.Infrastructure;

namespace VolunteerBroker.Repositories.Tests;

public sealed class ServiceRequestRepositoryTests
{
    [Fact]
    public async Task CreateGetAndUpdateAsync_Works()
    {
        await using var db = new SqliteTestDatabase();
        await db.InitializeAsync();

        var organisationRepository = new OrganisationRepository(db.ConnectionFactory);
        var requestRepository = new ServiceRequestRepository(db.ConnectionFactory);

        var organisation = new Organisation
        {
            Id = Guid.NewGuid(),
            Name = "Community Hub",
            ContactEmail = "hello@hub.test",
            ContactPhone = "+44-555-0200",
            ServiceArea = "Merseyside",
            CreatedUtc = DateTime.UtcNow,
        };

        await organisationRepository.CreateAsync(organisation);

        var request = new ServiceRequest
        {
            Id = Guid.NewGuid(),
            OrganisationId = organisation.Id,
            RequesterName = "Jamie Green",
            RequesterContact = "jamie@hub.test",
            BeneficiaryName = "Elaine Green",
            ServiceType = "Transport",
            Description = "Weekly hospital transport",
            HoursRequestedPerWeek = 3.5m,
            Status = "Open",
            CreatedUtc = DateTime.UtcNow,
        };

        await requestRepository.CreateAsync(request);
        var loaded = await requestRepository.GetByIdAsync(request.Id);

        Assert.NotNull(loaded);
        Assert.Equal(3.5m, loaded.HoursRequestedPerWeek);

        var updated = new ServiceRequest
        {
            Id = loaded.Id,
            OrganisationId = loaded.OrganisationId,
            RequesterName = loaded.RequesterName,
            RequesterContact = loaded.RequesterContact,
            BeneficiaryName = loaded.BeneficiaryName,
            ServiceType = loaded.ServiceType,
            Description = loaded.Description,
            HoursRequestedPerWeek = 4.0m,
            Status = "InProgress",
            CreatedUtc = loaded.CreatedUtc,
        };

        var ok = await requestRepository.UpdateAsync(updated);

        Assert.True(ok);
        var reloaded = await requestRepository.GetByIdAsync(request.Id);
        Assert.NotNull(reloaded);
        Assert.Equal("InProgress", reloaded.Status);
        Assert.Equal(4.0m, reloaded.HoursRequestedPerWeek);
    }
}
