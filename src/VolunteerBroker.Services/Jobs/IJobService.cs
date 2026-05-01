using VolunteerBroker.Domain.Models;
using VolunteerBroker.Services.Models;

namespace VolunteerBroker.Services.Jobs;

public interface IJobService
{
    Task<Job> CreateAsync(Guid organisationId, UpsertJobInput input, CancellationToken cancellationToken = default);

    Task<Job?> UpdateAsync(Guid organisationId, Guid jobId, UpsertJobInput input, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Job>> ListByOrganisationAsync(Guid organisationId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Job>> ListAvailableAsync(DateTime asOfUtc, CancellationToken cancellationToken = default);
}
