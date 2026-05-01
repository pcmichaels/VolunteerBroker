namespace VolunteerBroker.Domain.Models;

public sealed class VolunteeringActivity
{
    public Guid Id { get; init; }

    public Guid VolunteerId { get; init; }

    public Guid? ServiceRequestId { get; init; }

    public Guid? SkillOfferId { get; init; }

    public string Location { get; init; } = string.Empty;

    public decimal HoursDelivered { get; init; }

    public DateTime ActivityDateUtc { get; init; }

    public string Notes { get; init; } = string.Empty;
}
