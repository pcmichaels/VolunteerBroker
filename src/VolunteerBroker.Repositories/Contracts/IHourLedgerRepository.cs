using VolunteerBroker.Domain.Models;

namespace VolunteerBroker.Repositories.Contracts;

public interface IHourLedgerRepository
{
    Task<HourLedgerSummary> GetGlobalSummaryAsync(CancellationToken cancellationToken = default);

    Task<HourLedgerSummary> GetRequestSummaryAsync(Guid serviceRequestId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<RequestHourReportItem>> ListOrganisationRequestReportsAsync(Guid organisationId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<RequestHourReportItem>> ListVolunteerRequestReportsAsync(Guid volunteerId, CancellationToken cancellationToken = default);
}
