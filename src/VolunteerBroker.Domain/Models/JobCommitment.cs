namespace VolunteerBroker.Domain.Models;

public sealed class JobCommitment
{
    public Guid Id { get; init; }

    public Guid JobId { get; init; }

    public Guid VolunteerId { get; init; }

    public string ElectionType { get; init; } = string.Empty;

    public decimal? CommittedHoursPerWeek { get; init; }

    public string? CommittedTaskScope { get; init; }

    public string Status { get; init; } = "Active";

    public DateTime CreatedUtc { get; init; }
}
