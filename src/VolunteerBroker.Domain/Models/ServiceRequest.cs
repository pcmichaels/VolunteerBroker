namespace VolunteerBroker.Domain.Models;

public sealed class ServiceRequest
{
    public Guid Id { get; init; }

    public Guid? OrganisationId { get; init; }

    public string RequesterName { get; init; } = string.Empty;

    public string RequesterContact { get; init; } = string.Empty;

    public string BeneficiaryName { get; init; } = string.Empty;

    public string ServiceType { get; init; } = string.Empty;

    public string Description { get; init; } = string.Empty;

    public decimal HoursRequestedPerWeek { get; init; }

    public string Status { get; init; } = "Open";

    public DateTime CreatedUtc { get; init; }
}
