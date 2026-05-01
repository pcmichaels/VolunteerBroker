using VolunteerBroker.Repositories.Contracts;
using VolunteerBroker.Services.Models;

namespace VolunteerBroker.Services.Volunteer;

public sealed class VolunteerAccountService(
    IVolunteerRepository volunteerRepository,
    IVolunteeringActivityRepository activityRepository,
    ISkillOfferRepository skillOfferRepository) : IVolunteerAccountService
{
    public async Task<VolunteerAccountView?> GetAccountAsync(Guid volunteerId, CancellationToken cancellationToken = default)
    {
        var volunteer = await volunteerRepository.GetByIdAsync(volunteerId, cancellationToken);
        if (volunteer is null)
        {
            return null;
        }

        var history = await activityRepository.ListByVolunteerAsync(volunteerId, cancellationToken);
        var offers = await skillOfferRepository.ListByVolunteerAsync(volunteerId, cancellationToken);
        var activeOffers = offers.Where(x => x.IsActive).ToArray();

        return new VolunteerAccountView
        {
            Volunteer = volunteer,
            ActivityHistory = history,
            ActiveOffers = activeOffers,
            TotalContributedHours = history.Sum(x => x.HoursDelivered),
            ActivityLocations = history.Select(x => x.Location).Distinct(StringComparer.OrdinalIgnoreCase).ToArray()
        };
    }
}
