using VolunteerBroker.Domain.Models;

namespace VolunteerBroker.Repositories.Contracts;

public interface IVolunteerRepository
{
    Task<Volunteer> CreateAsync(Volunteer volunteer, CancellationToken cancellationToken = default);

    Task<Volunteer?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Volunteer>> ListAsync(CancellationToken cancellationToken = default);

    Task<bool> UpdateAsync(Volunteer volunteer, CancellationToken cancellationToken = default);
}
