using VolunteerBroker.Domain.Models;

namespace VolunteerBroker.Repositories.Contracts;

public interface IOrganisationRepository
{
    Task<Organisation> CreateAsync(Organisation organisation, CancellationToken cancellationToken = default);

    Task<Organisation?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Organisation>> ListAsync(CancellationToken cancellationToken = default);

    Task<bool> UpdateAsync(Organisation organisation, CancellationToken cancellationToken = default);
}
