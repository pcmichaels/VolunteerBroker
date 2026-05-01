namespace VolunteerBroker.Services.Models;

public sealed class UpsertSkillOfferInput
{
    public required string ServiceType { get; init; }

    public decimal HoursAvailablePerWeek { get; init; }

    public string Notes { get; init; } = string.Empty;

    public bool IsActive { get; init; } = true;
}
