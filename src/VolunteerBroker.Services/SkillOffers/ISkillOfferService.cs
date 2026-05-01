using VolunteerBroker.Domain.Models;
using VolunteerBroker.Services.Models;

namespace VolunteerBroker.Services.SkillOffers;

public interface ISkillOfferService
{
    Task<SkillOffer> CreateAsync(Guid volunteerId, UpsertSkillOfferInput input, CancellationToken cancellationToken = default);

    Task<SkillOffer?> UpdateAsync(Guid offerId, UpsertSkillOfferInput input, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SkillOffer>> ListByVolunteerAsync(Guid volunteerId, CancellationToken cancellationToken = default);
}
