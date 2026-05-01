namespace VolunteerBroker.Services.Models;

public sealed class CreateServiceRequestInput
{
    public Guid? OrganisationId { get; init; }

    public required string RequesterName { get; init; }

    public required string RequesterContact { get; init; }

    public required string BeneficiaryName { get; init; }

    public required string ServiceType { get; init; }

    public required string Description { get; init; }

    public decimal HoursRequestedPerWeek { get; init; }
}
