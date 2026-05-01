using VolunteerBroker.Domain.Models;

namespace VolunteerBroker.Repositories.Contracts;

public interface IRequestMatchRepository
{
    Task<RequestMatch> CreateAsync(RequestMatch match, CancellationToken cancellationToken = default);

    Task<RequestMatch?> GetByRequestAndOfferAsync(Guid serviceRequestId, Guid skillOfferId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<RequestMatch>> ListByRequestAsync(Guid serviceRequestId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<RequestMatch>> ListByVolunteerAsync(Guid volunteerId, CancellationToken cancellationToken = default);
}
