namespace VolunteerBroker.Domain.Models;

public sealed class Organisation
{
    public Guid Id { get; init; }

    public string Name { get; init; } = string.Empty;

    public string ContactEmail { get; init; } = string.Empty;

    public string ContactPhone { get; init; } = string.Empty;

    public string ServiceArea { get; init; } = string.Empty;

    public DateTime CreatedUtc { get; init; }
}
