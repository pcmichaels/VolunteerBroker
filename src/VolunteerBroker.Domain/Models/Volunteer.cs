namespace VolunteerBroker.Domain.Models;

public sealed class Volunteer
{
    public Guid Id { get; init; }

    public string DisplayName { get; init; } = string.Empty;

    public string Email { get; init; } = string.Empty;

    public string Phone { get; init; } = string.Empty;

    public string HomeLocation { get; init; } = string.Empty;

    public DateTime CreatedUtc { get; init; }
}
