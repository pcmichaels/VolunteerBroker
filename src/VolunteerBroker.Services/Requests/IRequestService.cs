using VolunteerBroker.Domain.Models;
using VolunteerBroker.Services.Models;

namespace VolunteerBroker.Services.Requests;

public interface IRequestService
{
    Task<ServiceRequest> CreateAsync(CreateServiceRequestInput input, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ServiceRequest>> ListAsync(CancellationToken cancellationToken = default);
}
