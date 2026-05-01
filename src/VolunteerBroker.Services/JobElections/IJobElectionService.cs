using VolunteerBroker.Domain.Models;
using VolunteerBroker.Services.Models;

namespace VolunteerBroker.Services.JobElections;

public interface IJobElectionService
{
    Task<JobCommitment> ElectAsync(Guid volunteerId, Guid jobId, CreateJobElectionInput input, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<VolunteerCompletedJobSummary>> ListCompletedJobsAsync(Guid volunteerId, CancellationToken cancellationToken = default);
}
