using VolunteerBroker.Domain.Models;

namespace VolunteerBroker.Services.Models;

public sealed class OrganisationDashboardView
{
    public required global::VolunteerBroker.Domain.Models.Organisation Organisation { get; init; }

    public required IReadOnlyList<ServiceRequest> Requests { get; init; }
}
