using VolunteerBroker.Domain.Models;
using VolunteerBroker.Repositories.Repositories;
using VolunteerBroker.Repositories.Tests.Infrastructure;

namespace VolunteerBroker.Repositories.Tests;

public sealed class HourLedgerRepositoryTests
{
    [Fact]
    public async Task GlobalAndRequestSummaries_ReturnExpectedTotals()
    {
        await using var db = new SqliteTestDatabase();
        await db.InitializeAsync();

        var volunteerRepository = new VolunteerRepository(db.ConnectionFactory);
        var requestRepository = new ServiceRequestRepository(db.ConnectionFactory);
        var offerRepository = new SkillOfferRepository(db.ConnectionFactory);
        var matchRepository = new RequestMatchRepository(db.ConnectionFactory);
        var activityRepository = new VolunteeringActivityRepository(db.ConnectionFactory);
        var hourLedgerRepository = new HourLedgerRepository(db.ConnectionFactory);

        var volunteer = new Volunteer
        {
            Id = Guid.NewGuid(),
            DisplayName = "Alex Rivera",
            Email = "alex@example.test",
            Phone = "+44-555-0300",
            HomeLocation = "Manchester",
            CreatedUtc = DateTime.UtcNow,
        };
        await volunteerRepository.CreateAsync(volunteer);

        var serviceRequest = new ServiceRequest
        {
            Id = Guid.NewGuid(),
            RequesterName = "Priya Patel",
            RequesterContact = "priya@example.test",
            BeneficiaryName = "Mo Patel",
            ServiceType = "Companionship",
            Description = "Evening companionship",
            HoursRequestedPerWeek = 5.0m,
            Status = "Open",
            CreatedUtc = DateTime.UtcNow,
        };
        await requestRepository.CreateAsync(serviceRequest);

        var skillOffer = new SkillOffer
        {
            Id = Guid.NewGuid(),
            VolunteerId = volunteer.Id,
            ServiceType = "Companionship",
            HoursAvailablePerWeek = 4.0m,
            Notes = "Weekday evenings",
            IsActive = true,
            CreatedUtc = DateTime.UtcNow,
            UpdatedUtc = DateTime.UtcNow,
        };
        await offerRepository.CreateAsync(skillOffer);

        await matchRepository.CreateAsync(new RequestMatch
        {
            Id = Guid.NewGuid(),
            ServiceRequestId = serviceRequest.Id,
            SkillOfferId = skillOffer.Id,
            MatchedUtc = DateTime.UtcNow,
        });

        await activityRepository.CreateAsync(new VolunteeringActivity
        {
            Id = Guid.NewGuid(),
            VolunteerId = volunteer.Id,
            ServiceRequestId = serviceRequest.Id,
            SkillOfferId = skillOffer.Id,
            Location = "Bolton",
            HoursDelivered = 2.5m,
            ActivityDateUtc = DateTime.UtcNow,
            Notes = "Initial support",
        });

        var global = await hourLedgerRepository.GetGlobalSummaryAsync();
        Assert.Equal(5.0m, global.RequestedHours);
        Assert.Equal(4.0m, global.OfferedHours);
        Assert.Equal(2.5m, global.DeliveredHours);

        var perRequest = await hourLedgerRepository.GetRequestSummaryAsync(serviceRequest.Id);
        Assert.Equal(5.0m, perRequest.RequestedHours);
        Assert.Equal(4.0m, perRequest.OfferedHours);
        Assert.Equal(2.5m, perRequest.DeliveredHours);

        var volunteerReport = await hourLedgerRepository.ListVolunteerRequestReportsAsync(volunteer.Id);
        Assert.Single(volunteerReport);
        Assert.Equal(1, volunteerReport[0].MatchCount);

        var organisation = new Organisation
        {
            Id = Guid.NewGuid(),
            Name = "Org",
            ContactEmail = "o@test",
            ContactPhone = "1",
            ServiceArea = "Area",
            CreatedUtc = DateTime.UtcNow,
        };
        var orgRepository = new OrganisationRepository(db.ConnectionFactory);
        await orgRepository.CreateAsync(organisation);

        var orgRequest = new ServiceRequest
        {
            Id = Guid.NewGuid(),
            OrganisationId = organisation.Id,
            RequesterName = "R",
            RequesterContact = "r@test",
            BeneficiaryName = "B",
            ServiceType = "Companionship",
            Description = "d",
            HoursRequestedPerWeek = 1.5m,
            Status = "Open",
            CreatedUtc = DateTime.UtcNow,
        };
        await requestRepository.CreateAsync(orgRequest);

        var orgReport = await hourLedgerRepository.ListOrganisationRequestReportsAsync(organisation.Id);
        Assert.Single(orgReport);
        Assert.Equal(orgRequest.Id, orgReport[0].ServiceRequestId);
    }
}
