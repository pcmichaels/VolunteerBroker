using VolunteerBroker.Domain.Models;

namespace VolunteerBroker.Repositories.Contracts;

public interface IVolunteeringActivityRepository
{
    Task<VolunteeringActivity> CreateAsync(VolunteeringActivity activity, CancellationToken cancellationToken = default);

    Task<VolunteeringActivity?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<VolunteeringActivity>> ListByVolunteerAsync(Guid volunteerId, CancellationToken cancellationToken = default);
}
