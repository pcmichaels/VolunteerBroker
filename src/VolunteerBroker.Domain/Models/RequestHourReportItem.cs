namespace VolunteerBroker.Domain.Models;

public sealed class RequestHourReportItem
{
    public Guid ServiceRequestId { get; init; }

    public string ServiceType { get; init; } = string.Empty;

    public string BeneficiaryName { get; init; } = string.Empty;

    public decimal RequestedHours { get; init; }

    public decimal OfferedHours { get; init; }

    public decimal DeliveredHours { get; init; }

    public int MatchCount { get; init; }
}
