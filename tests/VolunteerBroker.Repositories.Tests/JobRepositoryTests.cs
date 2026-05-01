using VolunteerBroker.Domain.Models;
using VolunteerBroker.Repositories.Repositories;
using VolunteerBroker.Repositories.Tests.Infrastructure;

namespace VolunteerBroker.Repositories.Tests;

public sealed class JobRepositoryTests
{
    [Fact]
    public async Task CreateListAvailableUpdateAndLegacyLink_Works()
    {
        await using var db = new SqliteTestDatabase();
        await db.InitializeAsync();

        var organisationRepository = new OrganisationRepository(db.ConnectionFactory);
        var serviceRequestRepository = new ServiceRequestRepository(db.ConnectionFactory);
        var jobRepository = new JobRepository(db.ConnectionFactory);

        var organisation = new Organisation
        {
            Id = Guid.NewGuid(),
            Name = "Hope Trust",
            ContactEmail = "org@test",
            ContactPhone = "+44-111",
            ServiceArea = "Leeds",
            CreatedUtc = DateTime.UtcNow,
        };
        await organisationRepository.CreateAsync(organisation);

        var serviceRequest = new ServiceRequest
        {
            Id = Guid.NewGuid(),
            OrganisationId = organisation.Id,
            RequesterName = "Pat",
            RequesterContact = "pat@test",
            BeneficiaryName = "Kim",
            ServiceType = "Transport",
            Description = "Hospital visits",
            HoursRequestedPerWeek = 3,
            Status = "Open",
            CreatedUtc = DateTime.UtcNow,
        };
        await serviceRequestRepository.CreateAsync(serviceRequest);

        var now = DateTime.UtcNow;
        var job = new Job
        {
            Id = Guid.NewGuid(),
            RequestorType = "Organisation",
            RequestorName = organisation.Name,
            RequestorContact = organisation.ContactEmail,
            OrganisationId = organisation.Id,
            LegacyServiceRequestId = serviceRequest.Id,
            Title = "Volunteer Driver",
            Description = "Drive to appointments",
            HoursPerWeek = 4,
            TaskDefinition = null,
            StartUtc = now.AddDays(-1),
            EndUtc = null,
            Status = "Open",
            CreatedUtc = now,
        };

        await jobRepository.CreateAsync(job);

        var linked = await jobRepository.GetByLegacyServiceRequestIdAsync(serviceRequest.Id);
        Assert.NotNull(linked);
        Assert.Equal(job.Id, linked.Id);

        var available = await jobRepository.ListAvailableAsync(now);
        Assert.Contains(available, x => x.Id == job.Id);

        var byOrg = await jobRepository.ListByOrganisationAsync(organisation.Id);
        Assert.Contains(byOrg, x => x.Id == job.Id);

        var closed = new Job
        {
            Id = job.Id,
            RequestorType = job.RequestorType,
            RequestorName = job.RequestorName,
            RequestorContact = job.RequestorContact,
            OrganisationId = job.OrganisationId,
            LegacyServiceRequestId = job.LegacyServiceRequestId,
            Title = job.Title,
            Description = job.Description,
            HoursPerWeek = job.HoursPerWeek,
            TaskDefinition = job.TaskDefinition,
            StartUtc = job.StartUtc,
            EndUtc = job.EndUtc,
            Status = "Closed",
            CreatedUtc = job.CreatedUtc,
        };

        var updated = await jobRepository.UpdateAsync(closed);
        Assert.True(updated);

        var availableAfterClose = await jobRepository.ListAvailableAsync(now);
        Assert.DoesNotContain(availableAfterClose, x => x.Id == job.Id);
    }
}
