namespace VolunteerBroker.Domain.Models;

public sealed class HourLedgerSummary
{
    public Guid? ServiceRequestId { get; init; }

    public decimal RequestedHours { get; init; }

    public decimal OfferedHours { get; init; }

    public decimal DeliveredHours { get; init; }
}
