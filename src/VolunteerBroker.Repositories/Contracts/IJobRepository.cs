using VolunteerBroker.Domain.Models;

namespace VolunteerBroker.Repositories.Contracts;

public interface IJobRepository
{
    Task<Job> CreateAsync(Job job, CancellationToken cancellationToken = default);

    Task<Job?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<Job?> GetByLegacyServiceRequestIdAsync(Guid serviceRequestId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Job>> ListAvailableAsync(DateTime asOfUtc, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Job>> ListByOrganisationAsync(Guid organisationId, CancellationToken cancellationToken = default);

    Task<bool> UpdateAsync(Job job, CancellationToken cancellationToken = default);
}
