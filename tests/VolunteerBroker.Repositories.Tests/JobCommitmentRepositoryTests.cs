using Microsoft.Data.Sqlite;
using VolunteerBroker.Domain.Models;
using VolunteerBroker.Repositories.Repositories;
using VolunteerBroker.Repositories.Tests.Infrastructure;

namespace VolunteerBroker.Repositories.Tests;

public sealed class JobCommitmentRepositoryTests
{
    [Fact]
    public async Task CreateWholeAndPartialElection_AndList_Works()
    {
        await using var db = new SqliteTestDatabase();
        await db.InitializeAsync();

        var volunteerRepository = new VolunteerRepository(db.ConnectionFactory);
        var jobRepository = new JobRepository(db.ConnectionFactory);
        var commitmentRepository = new JobCommitmentRepository(db.ConnectionFactory);

        var volunteer = new Volunteer
        {
            Id = Guid.NewGuid(),
            DisplayName = "Taylor",
            Email = "taylor@test",
            Phone = "+44-222",
            HomeLocation = "York",
            CreatedUtc = DateTime.UtcNow,
        };
        await volunteerRepository.CreateAsync(volunteer);

        var job = new Job
        {
            Id = Guid.NewGuid(),
            RequestorType = "Individual",
            RequestorName = "Rita",
            RequestorContact = "rita@test",
            OrganisationId = null,
            LegacyServiceRequestId = null,
            Title = "Meal prep support",
            Description = "Twice weekly",
            HoursPerWeek = null,
            TaskDefinition = "Prepare and deliver meals",
            StartUtc = DateTime.UtcNow.AddDays(-2),
            EndUtc = DateTime.UtcNow.AddDays(15),
            Status = "Open",
            CreatedUtc = DateTime.UtcNow,
        };
        await jobRepository.CreateAsync(job);

        var whole = new JobCommitment
        {
            Id = Guid.NewGuid(),
            JobId = job.Id,
            VolunteerId = volunteer.Id,
            ElectionType = "Whole",
            CommittedHoursPerWeek = null,
            CommittedTaskScope = null,
            Status = "Active",
            CreatedUtc = DateTime.UtcNow,
        };
        await commitmentRepository.CreateAsync(whole);

        var byJob = await commitmentRepository.ListByJobAsync(job.Id);
        Assert.Single(byJob);

        var loaded = await commitmentRepository.GetByJobAndVolunteerAsync(job.Id, volunteer.Id);
        Assert.NotNull(loaded);
        Assert.Equal("Whole", loaded.ElectionType);
    }

    [Fact]
    public async Task PartialElectionWithoutHoursOrScope_FailsByConstraint()
    {
        await using var db = new SqliteTestDatabase();
        await db.InitializeAsync();

        var volunteerRepository = new VolunteerRepository(db.ConnectionFactory);
        var jobRepository = new JobRepository(db.ConnectionFactory);
        var commitmentRepository = new JobCommitmentRepository(db.ConnectionFactory);

        var volunteer = new Volunteer
        {
            Id = Guid.NewGuid(),
            DisplayName = "Jordan",
            Email = "jordan@test",
            Phone = "+44-333",
            HomeLocation = "Hull",
            CreatedUtc = DateTime.UtcNow,
        };
        await volunteerRepository.CreateAsync(volunteer);

        var job = new Job
        {
            Id = Guid.NewGuid(),
            RequestorType = "Individual",
            RequestorName = "Lina",
            RequestorContact = "lina@test",
            OrganisationId = null,
            LegacyServiceRequestId = null,
            Title = "Garden help",
            Description = "Weekly weeding",
            HoursPerWeek = 2,
            TaskDefinition = null,
            StartUtc = DateTime.UtcNow.AddDays(-2),
            EndUtc = null,
            Status = "Open",
            CreatedUtc = DateTime.UtcNow,
        };
        await jobRepository.CreateAsync(job);

        var invalid = new JobCommitment
        {
            Id = Guid.NewGuid(),
            JobId = job.Id,
            VolunteerId = volunteer.Id,
            ElectionType = "Partial",
            CommittedHoursPerWeek = null,
            CommittedTaskScope = null,
            Status = "Active",
            CreatedUtc = DateTime.UtcNow,
        };

        await Assert.ThrowsAsync<SqliteException>(() => commitmentRepository.CreateAsync(invalid));
    }
}
