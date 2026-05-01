namespace VolunteerBroker.Services.Models;

public sealed class CreateRequestMatchInput
{
    public Guid ServiceRequestId { get; init; }

    public Guid SkillOfferId { get; init; }
}
