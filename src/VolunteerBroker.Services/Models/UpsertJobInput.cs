namespace VolunteerBroker.Services.Models;

public sealed class UpsertJobInput
{
    public string RequestorType { get; init; } = string.Empty;

    public string RequestorName { get; init; } = string.Empty;

    public string RequestorContact { get; init; } = string.Empty;

    public Guid? LegacyServiceRequestId { get; init; }

    public string Title { get; init; } = string.Empty;

    public string Description { get; init; } = string.Empty;

    public decimal? HoursPerWeek { get; init; }

    public string? TaskDefinition { get; init; }

    public DateTime StartUtc { get; init; }

    public DateTime? EndUtc { get; init; }

    public string Status { get; init; } = "Open";
}
