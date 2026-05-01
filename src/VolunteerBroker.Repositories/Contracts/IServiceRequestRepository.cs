using VolunteerBroker.Domain.Models;

namespace VolunteerBroker.Repositories.Contracts;

public interface IServiceRequestRepository
{
    Task<ServiceRequest> CreateAsync(ServiceRequest request, CancellationToken cancellationToken = default);

    Task<ServiceRequest?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ServiceRequest>> ListAsync(CancellationToken cancellationToken = default);

    Task<bool> UpdateAsync(ServiceRequest request, CancellationToken cancellationToken = default);
}
