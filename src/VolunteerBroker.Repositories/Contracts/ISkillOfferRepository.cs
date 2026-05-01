using VolunteerBroker.Domain.Models;

namespace VolunteerBroker.Repositories.Contracts;

public interface ISkillOfferRepository
{
    Task<SkillOffer> CreateAsync(SkillOffer offer, CancellationToken cancellationToken = default);

    Task<SkillOffer?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SkillOffer>> ListByVolunteerAsync(Guid volunteerId, CancellationToken cancellationToken = default);

    Task<bool> UpdateAsync(SkillOffer offer, CancellationToken cancellationToken = default);
}
