using VolunteerBroker.Domain.Models;

namespace VolunteerBroker.Services.Models;

public sealed class VolunteerAccountView
{
    public required global::VolunteerBroker.Domain.Models.Volunteer Volunteer { get; init; }

    public required IReadOnlyList<VolunteeringActivity> ActivityHistory { get; init; }

    public required IReadOnlyList<SkillOffer> ActiveOffers { get; init; }

    public decimal TotalContributedHours { get; init; }

    public required IReadOnlyList<string> ActivityLocations { get; init; }
}
