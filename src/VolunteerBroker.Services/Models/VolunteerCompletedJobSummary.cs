namespace VolunteerBroker.Services.Models;

public sealed class VolunteerCompletedJobSummary
{
    public Guid JobId { get; init; }

    public string Title { get; init; } = string.Empty;

    public string RequestorName { get; init; } = string.Empty;

    public string ElectionType { get; init; } = string.Empty;

    public decimal? CommittedHoursPerWeek { get; init; }

    public string? CommittedTaskScope { get; init; }

    public DateTime CompletedUtc { get; init; }
}
