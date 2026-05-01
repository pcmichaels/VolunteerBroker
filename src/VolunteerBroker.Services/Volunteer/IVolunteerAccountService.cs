using VolunteerBroker.Services.Models;

namespace VolunteerBroker.Services.Volunteer;

public interface IVolunteerAccountService
{
    Task<VolunteerAccountView?> GetAccountAsync(Guid volunteerId, CancellationToken cancellationToken = default);
}
