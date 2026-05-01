using VolunteerBroker.Domain.Models;
using VolunteerBroker.Repositories.Contracts;
using VolunteerBroker.Services.Models;

namespace VolunteerBroker.Services.Jobs;

public sealed class JobService(
    IOrganisationRepository organisationRepository,
    IServiceRequestRepository serviceRequestRepository,
    IJobRepository jobRepository) : IJobService
{
    public async Task<Job> CreateAsync(Guid organisationId, UpsertJobInput input, CancellationToken cancellationToken = default)
    {
        var organisation = await organisationRepository.GetByIdAsync(organisationId, cancellationToken)
            ?? throw new InvalidOperationException("Organisation was not found.");

        if (input.LegacyServiceRequestId.HasValue)
        {
            var request = await serviceRequestRepository.GetByIdAsync(input.LegacyServiceRequestId.Value, cancellationToken)
                ?? throw new InvalidOperationException("Legacy service request was not found.");

            if (request.OrganisationId != organisationId)
            {
                throw new InvalidOperationException("Legacy service request must belong to the same organisation.");
            }
        }

        var requestorName = string.IsNullOrWhiteSpace(input.RequestorName)
            ? organisation.Name
            : input.RequestorName.Trim();

        var job = new Job
        {
            Id = Guid.NewGuid(),
            RequestorType = "Organisation",
            RequestorName = requestorName,
            RequestorContact = input.RequestorContact.Trim(),
            OrganisationId = organisationId,
            LegacyServiceRequestId = input.LegacyServiceRequestId,
            Title = input.Title.Trim(),
            Description = input.Description.Trim(),
            HoursPerWeek = input.HoursPerWeek,
            TaskDefinition = string.IsNullOrWhiteSpace(input.TaskDefinition) ? null : input.TaskDefinition.Trim(),
            StartUtc = input.StartUtc,
            EndUtc = input.EndUtc,
            Status = string.IsNullOrWhiteSpace(input.Status) ? "Open" : input.Status,
            CreatedUtc = DateTime.UtcNow,
        };

        await jobRepository.CreateAsync(job, cancellationToken);
        return job;
    }

    public async Task<Job?> UpdateAsync(Guid organisationId, Guid jobId, UpsertJobInput input, CancellationToken cancellationToken = default)
    {
        var existing = await jobRepository.GetByIdAsync(jobId, cancellationToken);
        if (existing is null)
        {
            return null;
        }

        if (existing.OrganisationId != organisationId)
        {
            throw new InvalidOperationException("Organisation can only update its own jobs.");
        }

        if (input.LegacyServiceRequestId.HasValue)
        {
            var request = await serviceRequestRepository.GetByIdAsync(input.LegacyServiceRequestId.Value, cancellationToken)
                ?? throw new InvalidOperationException("Legacy service request was not found.");

            if (request.OrganisationId != organisationId)
            {
                throw new InvalidOperationException("Legacy service request must belong to the same organisation.");
            }
        }

        var updated = new Job
        {
            Id = existing.Id,
            RequestorType = existing.RequestorType,
            RequestorName = string.IsNullOrWhiteSpace(input.RequestorName) ? existing.RequestorName : input.RequestorName.Trim(),
            RequestorContact = input.RequestorContact.Trim(),
            OrganisationId = existing.OrganisationId,
            LegacyServiceRequestId = input.LegacyServiceRequestId,
            Title = input.Title.Trim(),
            Description = input.Description.Trim(),
            HoursPerWeek = input.HoursPerWeek,
            TaskDefinition = string.IsNullOrWhiteSpace(input.TaskDefinition) ? null : input.TaskDefinition.Trim(),
            StartUtc = input.StartUtc,
            EndUtc = input.EndUtc,
            Status = string.IsNullOrWhiteSpace(input.Status) ? existing.Status : input.Status,
            CreatedUtc = existing.CreatedUtc,
        };

        var ok = await jobRepository.UpdateAsync(updated, cancellationToken);
        return ok ? updated : null;
    }

    public Task<IReadOnlyList<Job>> ListByOrganisationAsync(Guid organisationId, CancellationToken cancellationToken = default)
    {
        return jobRepository.ListByOrganisationAsync(organisationId, cancellationToken);
    }

    public Task<IReadOnlyList<Job>> ListAvailableAsync(DateTime asOfUtc, CancellationToken cancellationToken = default)
    {
        return jobRepository.ListAvailableAsync(asOfUtc, cancellationToken);
    }
}
