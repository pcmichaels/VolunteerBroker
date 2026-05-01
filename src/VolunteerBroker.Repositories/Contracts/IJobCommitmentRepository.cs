using VolunteerBroker.Domain.Models;

namespace VolunteerBroker.Repositories.Contracts;

public interface IJobCommitmentRepository
{
    Task<JobCommitment> CreateAsync(JobCommitment commitment, CancellationToken cancellationToken = default);

    Task<JobCommitment?> GetByJobAndVolunteerAsync(Guid jobId, Guid volunteerId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<JobCommitment>> ListByJobAsync(Guid jobId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<JobCommitment>> ListByVolunteerAsync(Guid volunteerId, CancellationToken cancellationToken = default);
}
