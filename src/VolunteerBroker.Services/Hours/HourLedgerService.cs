using VolunteerBroker.Domain.Models;
using VolunteerBroker.Repositories.Contracts;

namespace VolunteerBroker.Services.Hours;

public sealed class HourLedgerService(IHourLedgerRepository hourLedgerRepository) : IHourLedgerService
{
    public Task<HourLedgerSummary> GetGlobalSummaryAsync(CancellationToken cancellationToken = default)
    {
        return hourLedgerRepository.GetGlobalSummaryAsync(cancellationToken);
    }

    public Task<HourLedgerSummary> GetRequestSummaryAsync(Guid serviceRequestId, CancellationToken cancellationToken = default)
    {
        return hourLedgerRepository.GetRequestSummaryAsync(serviceRequestId, cancellationToken);
    }

    public Task<IReadOnlyList<RequestHourReportItem>> GetOrganisationRequestReportsAsync(Guid organisationId, CancellationToken cancellationToken = default)
    {
        return hourLedgerRepository.ListOrganisationRequestReportsAsync(organisationId, cancellationToken);
    }

    public Task<IReadOnlyList<RequestHourReportItem>> GetVolunteerRequestReportsAsync(Guid volunteerId, CancellationToken cancellationToken = default)
    {
        return hourLedgerRepository.ListVolunteerRequestReportsAsync(volunteerId, cancellationToken);
    }
}
