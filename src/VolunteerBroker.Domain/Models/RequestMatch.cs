namespace VolunteerBroker.Domain.Models;

public sealed class RequestMatch
{
    public Guid Id { get; init; }

    public Guid ServiceRequestId { get; init; }

    public Guid SkillOfferId { get; init; }

    public DateTime MatchedUtc { get; init; }
}
