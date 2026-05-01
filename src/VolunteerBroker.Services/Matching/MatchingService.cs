using VolunteerBroker.Domain.Models;
using VolunteerBroker.Repositories.Contracts;
using VolunteerBroker.Services.Models;

namespace VolunteerBroker.Services.Matching;

public sealed class MatchingService(
    IServiceRequestRepository serviceRequestRepository,
    ISkillOfferRepository skillOfferRepository,
    IRequestMatchRepository requestMatchRepository) : IMatchingService
{
    public async Task<RequestMatch> CreateMatchAsync(CreateRequestMatchInput input, CancellationToken cancellationToken = default)
    {
        var serviceRequest = await serviceRequestRepository.GetByIdAsync(input.ServiceRequestId, cancellationToken)
            ?? throw new InvalidOperationException("Service request was not found.");

        var skillOffer = await skillOfferRepository.GetByIdAsync(input.SkillOfferId, cancellationToken)
            ?? throw new InvalidOperationException("Skill offer was not found.");

        if (!skillOffer.IsActive)
        {
            throw new InvalidOperationException("Only active skill offers can be matched.");
        }

        if (!string.Equals(serviceRequest.ServiceType, skillOffer.ServiceType, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Service request and skill offer types must match.");
        }

        var existing = await requestMatchRepository.GetByRequestAndOfferAsync(input.ServiceRequestId, input.SkillOfferId, cancellationToken);
        if (existing is not null)
        {
            return existing;
        }

        var match = new RequestMatch
        {
            Id = Guid.NewGuid(),
            ServiceRequestId = input.ServiceRequestId,
            SkillOfferId = input.SkillOfferId,
            MatchedUtc = DateTime.UtcNow,
        };

        await requestMatchRepository.CreateAsync(match, cancellationToken);

        if (!string.Equals(serviceRequest.Status, "Matched", StringComparison.OrdinalIgnoreCase))
        {
            var updatedRequest = new ServiceRequest
            {
                Id = serviceRequest.Id,
                OrganisationId = serviceRequest.OrganisationId,
                RequesterName = serviceRequest.RequesterName,
                RequesterContact = serviceRequest.RequesterContact,
                BeneficiaryName = serviceRequest.BeneficiaryName,
                ServiceType = serviceRequest.ServiceType,
                Description = serviceRequest.Description,
                HoursRequestedPerWeek = serviceRequest.HoursRequestedPerWeek,
                Status = "Matched",
                CreatedUtc = serviceRequest.CreatedUtc,
            };

            await serviceRequestRepository.UpdateAsync(updatedRequest, cancellationToken);
        }

        return match;
    }

    public Task<IReadOnlyList<RequestMatch>> ListRequestMatchesAsync(Guid serviceRequestId, CancellationToken cancellationToken = default)
    {
        return requestMatchRepository.ListByRequestAsync(serviceRequestId, cancellationToken);
    }

    public Task<IReadOnlyList<RequestMatch>> ListVolunteerMatchesAsync(Guid volunteerId, CancellationToken cancellationToken = default)
    {
        return requestMatchRepository.ListByVolunteerAsync(volunteerId, cancellationToken);
    }
}
