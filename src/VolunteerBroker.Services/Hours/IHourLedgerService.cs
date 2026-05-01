using VolunteerBroker.Domain.Models;

namespace VolunteerBroker.Services.Hours;

public interface IHourLedgerService
{
    Task<HourLedgerSummary> GetGlobalSummaryAsync(CancellationToken cancellationToken = default);

    Task<HourLedgerSummary> GetRequestSummaryAsync(Guid serviceRequestId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<RequestHourReportItem>> GetOrganisationRequestReportsAsync(Guid organisationId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<RequestHourReportItem>> GetVolunteerRequestReportsAsync(Guid volunteerId, CancellationToken cancellationToken = default);
}
