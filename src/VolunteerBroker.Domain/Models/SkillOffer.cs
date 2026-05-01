namespace VolunteerBroker.Domain.Models;

public sealed class SkillOffer
{
    public Guid Id { get; init; }

    public Guid VolunteerId { get; init; }

    public string ServiceType { get; init; } = string.Empty;

    public decimal HoursAvailablePerWeek { get; init; }

    public string Notes { get; init; } = string.Empty;

    public bool IsActive { get; init; } = true;

    public DateTime CreatedUtc { get; init; }

    public DateTime UpdatedUtc { get; init; }
}
