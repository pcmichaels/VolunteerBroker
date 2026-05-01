using VolunteerBroker.Domain.Models;
using VolunteerBroker.Services.Models;

namespace VolunteerBroker.Services.Matching;

public interface IMatchingService
{
    Task<RequestMatch> CreateMatchAsync(CreateRequestMatchInput input, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<RequestMatch>> ListRequestMatchesAsync(Guid serviceRequestId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<RequestMatch>> ListVolunteerMatchesAsync(Guid volunteerId, CancellationToken cancellationToken = default);
}
