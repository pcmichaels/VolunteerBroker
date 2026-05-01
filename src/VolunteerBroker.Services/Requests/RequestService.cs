using VolunteerBroker.Domain.Models;
using VolunteerBroker.Repositories.Contracts;
using VolunteerBroker.Services.Models;

namespace VolunteerBroker.Services.Requests;

public sealed class RequestService(IServiceRequestRepository serviceRequestRepository) : IRequestService
{
    public async Task<ServiceRequest> CreateAsync(CreateServiceRequestInput input, CancellationToken cancellationToken = default)
    {
        var request = new ServiceRequest
        {
            Id = Guid.NewGuid(),
            OrganisationId = input.OrganisationId,
            RequesterName = input.RequesterName.Trim(),
            RequesterContact = input.RequesterContact.Trim(),
            BeneficiaryName = input.BeneficiaryName.Trim(),
            ServiceType = input.ServiceType.Trim(),
            Description = input.Description.Trim(),
            HoursRequestedPerWeek = input.HoursRequestedPerWeek,
            Status = "Open",
            CreatedUtc = DateTime.UtcNow
        };

        return await serviceRequestRepository.CreateAsync(request, cancellationToken);
    }

    public Task<IReadOnlyList<ServiceRequest>> ListAsync(CancellationToken cancellationToken = default)
    {
        return serviceRequestRepository.ListAsync(cancellationToken);
    }
}
