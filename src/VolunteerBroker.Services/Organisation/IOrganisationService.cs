using VolunteerBroker.Domain.Models;
using VolunteerBroker.Services.Models;

namespace VolunteerBroker.Services.Organisation;

public interface IOrganisationService
{
    Task<OrganisationDashboardView?> GetDashboardAsync(Guid organisationId, CancellationToken cancellationToken = default);

    Task<ServiceRequest> AddRequestAsync(CreateServiceRequestInput input, CancellationToken cancellationToken = default);
}
