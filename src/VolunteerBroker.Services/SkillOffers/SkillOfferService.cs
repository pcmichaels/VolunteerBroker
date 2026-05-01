using VolunteerBroker.Domain.Models;
using VolunteerBroker.Repositories.Contracts;
using VolunteerBroker.Services.Models;

namespace VolunteerBroker.Services.SkillOffers;

public sealed class SkillOfferService(
    IVolunteerRepository volunteerRepository,
    ISkillOfferRepository skillOfferRepository) : ISkillOfferService
{
    public async Task<SkillOffer> CreateAsync(Guid volunteerId, UpsertSkillOfferInput input, CancellationToken cancellationToken = default)
    {
        var volunteer = await volunteerRepository.GetByIdAsync(volunteerId, cancellationToken);
        if (volunteer is null)
        {
            throw new InvalidOperationException($"Volunteer '{volunteerId}' was not found.");
        }

        var now = DateTime.UtcNow;
        var offer = new SkillOffer
        {
            Id = Guid.NewGuid(),
            VolunteerId = volunteerId,
            ServiceType = input.ServiceType.Trim(),
            HoursAvailablePerWeek = input.HoursAvailablePerWeek,
            Notes = input.Notes.Trim(),
            IsActive = input.IsActive,
            CreatedUtc = now,
            UpdatedUtc = now
        };
        return await skillOfferRepository.CreateAsync(offer, cancellationToken);
    }

    public async Task<SkillOffer?> UpdateAsync(Guid offerId, UpsertSkillOfferInput input, CancellationToken cancellationToken = default)
    {
        var existing = await skillOfferRepository.GetByIdAsync(offerId, cancellationToken);
        if (existing is null)
        {
            return null;
        }

        var updated = new SkillOffer
        {
            Id = existing.Id,
            VolunteerId = existing.VolunteerId,
            ServiceType = input.ServiceType.Trim(),
            HoursAvailablePerWeek = input.HoursAvailablePerWeek,
            Notes = input.Notes.Trim(),
            IsActive = input.IsActive,
            CreatedUtc = existing.CreatedUtc,
            UpdatedUtc = DateTime.UtcNow
        };

        var saved = await skillOfferRepository.UpdateAsync(updated, cancellationToken);
        return saved ? updated : null;
    }

    public Task<IReadOnlyList<SkillOffer>> ListByVolunteerAsync(Guid volunteerId, CancellationToken cancellationToken = default)
    {
        return skillOfferRepository.ListByVolunteerAsync(volunteerId, cancellationToken);
    }
}
