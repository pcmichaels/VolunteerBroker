using Microsoft.Data.Sqlite;
using VolunteerBroker.Domain.Models;
using VolunteerBroker.Repositories.Abstractions;
using VolunteerBroker.Repositories.Contracts;

namespace VolunteerBroker.Repositories.Repositories;

public sealed class HourLedgerRepository(ISqliteConnectionFactory connectionFactory) : IHourLedgerRepository
{
    public async Task<HourLedgerSummary> GetGlobalSummaryAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        await using var cmd = connection.CreateCommand();
        cmd.CommandText = "SELECT RequestedHours, OfferedHours, DeliveredHours FROM HourLedger LIMIT 1;";

        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return new HourLedgerSummary();
        }

        return new HourLedgerSummary
        {
            RequestedHours = reader.GetDecimal(0),
            OfferedHours = reader.GetDecimal(1),
            DeliveredHours = reader.GetDecimal(2),
        };
    }

    public async Task<HourLedgerSummary> GetRequestSummaryAsync(Guid serviceRequestId, CancellationToken cancellationToken = default)
    {
        await using var connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        await using var cmd = connection.CreateCommand();
        cmd.CommandText = "SELECT COALESCE((SELECT HoursRequestedPerWeek FROM ServiceRequests WHERE Id = @ServiceRequestId), 0.0), COALESCE((SELECT SUM(so.HoursAvailablePerWeek) FROM SkillOffers so WHERE so.IsActive = 1 AND so.Id IN (SELECT DISTINCT SkillOfferId FROM RequestMatches WHERE ServiceRequestId = @ServiceRequestId)), 0.0), COALESCE((SELECT SUM(HoursDelivered) FROM VolunteeringActivities WHERE ServiceRequestId = @ServiceRequestId), 0.0);";
        cmd.Parameters.AddWithValue("@ServiceRequestId", serviceRequestId.ToString());

        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
        await reader.ReadAsync(cancellationToken);

        return new HourLedgerSummary
        {
            RequestedHours = reader.GetDecimal(0),
            OfferedHours = reader.GetDecimal(1),
            DeliveredHours = reader.GetDecimal(2),
        };
    }

    public async Task<IReadOnlyList<RequestHourReportItem>> ListOrganisationRequestReportsAsync(Guid organisationId, CancellationToken cancellationToken = default)
    {
        await using var connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        await using var cmd = connection.CreateCommand();
        cmd.CommandText = "SELECT sr.Id, sr.ServiceType, sr.BeneficiaryName, sr.HoursRequestedPerWeek, COALESCE((SELECT SUM(so.HoursAvailablePerWeek) FROM SkillOffers so WHERE so.IsActive = 1 AND so.Id IN (SELECT DISTINCT rm.SkillOfferId FROM RequestMatches rm WHERE rm.ServiceRequestId = sr.Id)), 0.0), COALESCE((SELECT SUM(va.HoursDelivered) FROM VolunteeringActivities va WHERE va.ServiceRequestId = sr.Id), 0.0), COALESCE((SELECT COUNT(*) FROM RequestMatches rm2 WHERE rm2.ServiceRequestId = sr.Id), 0) FROM ServiceRequests sr WHERE sr.OrganisationId = @OrganisationId ORDER BY sr.CreatedUtc DESC;";
        cmd.Parameters.AddWithValue("@OrganisationId", organisationId.ToString());

        return await ReadReportRowsAsync(cmd, cancellationToken);
    }

    public async Task<IReadOnlyList<RequestHourReportItem>> ListVolunteerRequestReportsAsync(Guid volunteerId, CancellationToken cancellationToken = default)
    {
        await using var connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        await using var cmd = connection.CreateCommand();
        cmd.CommandText = "SELECT DISTINCT sr.Id, sr.ServiceType, sr.BeneficiaryName, sr.HoursRequestedPerWeek, COALESCE((SELECT SUM(so.HoursAvailablePerWeek) FROM SkillOffers so WHERE so.IsActive = 1 AND so.Id IN (SELECT DISTINCT rm.SkillOfferId FROM RequestMatches rm WHERE rm.ServiceRequestId = sr.Id)), 0.0), COALESCE((SELECT SUM(va.HoursDelivered) FROM VolunteeringActivities va WHERE va.ServiceRequestId = sr.Id), 0.0), COALESCE((SELECT COUNT(*) FROM RequestMatches rm2 WHERE rm2.ServiceRequestId = sr.Id), 0) FROM ServiceRequests sr INNER JOIN RequestMatches rm ON rm.ServiceRequestId = sr.Id INNER JOIN SkillOffers soVolunteer ON soVolunteer.Id = rm.SkillOfferId WHERE soVolunteer.VolunteerId = @VolunteerId ORDER BY sr.CreatedUtc DESC;";
        cmd.Parameters.AddWithValue("@VolunteerId", volunteerId.ToString());

        return await ReadReportRowsAsync(cmd, cancellationToken);
    }

    private static async Task<IReadOnlyList<RequestHourReportItem>> ReadReportRowsAsync(SqliteCommand cmd, CancellationToken cancellationToken)
    {
        var results = new List<RequestHourReportItem>();
        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            results.Add(new RequestHourReportItem
            {
                ServiceRequestId = Guid.Parse(reader.GetString(0)),
                ServiceType = reader.GetString(1),
                BeneficiaryName = reader.GetString(2),
                RequestedHours = reader.GetDecimal(3),
                OfferedHours = reader.GetDecimal(4),
                DeliveredHours = reader.GetDecimal(5),
                MatchCount = reader.GetInt32(6),
            });
        }

        return results;
    }
}
