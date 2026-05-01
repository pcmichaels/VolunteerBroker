namespace VolunteerBroker.Services.Models;

public sealed class CreateJobElectionInput
{
    public string ElectionType { get; init; } = string.Empty;

    public decimal? CommittedHoursPerWeek { get; init; }

    public string? CommittedTaskScope { get; init; }
}
