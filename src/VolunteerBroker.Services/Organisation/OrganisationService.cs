using VolunteerBroker.Domain.Models;
using VolunteerBroker.Repositories.Contracts;
using VolunteerBroker.Services.Models;
using VolunteerBroker.Services.Requests;

namespace VolunteerBroker.Services.Organisation;

public sealed class OrganisationService(
    IOrganisationRepository organisationRepository,
    IServiceRequestRepository serviceRequestRepository,
    IRequestService requestService) : IOrganisationService
{
    public async Task<OrganisationDashboardView?> GetDashboardAsync(Guid organisationId, CancellationToken cancellationToken = default)
    {
        var organisation = await organisationRepository.GetByIdAsync(organisationId, cancellationToken);
        if (organisation is null)
        {
            return null;
        }

        var requests = await serviceRequestRepository.ListAsync(cancellationToken);
        var orgRequests = requests.Where(x => x.OrganisationId == organisationId).ToArray();

        return new OrganisationDashboardView
        {
            Organisation = organisation,
            Requests = orgRequests
        };
    }

    public Task<ServiceRequest> AddRequestAsync(CreateServiceRequestInput input, CancellationToken cancellationToken = default)
    {
        return requestService.CreateAsync(input, cancellationToken);
    }
}
