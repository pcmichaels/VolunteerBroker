using Microsoft.Data.Sqlite;
using VolunteerBroker.Domain.Models;
using VolunteerBroker.Repositories.Abstractions;
using VolunteerBroker.Repositories.Contracts;
using VolunteerBroker.Repositories.Infrastructure;

namespace VolunteerBroker.Repositories.Repositories;

public sealed class RequestMatchRepository(ISqliteConnectionFactory connectionFactory) : IRequestMatchRepository
{
    public async Task<RequestMatch> CreateAsync(RequestMatch match, CancellationToken cancellationToken = default)
    {
        await using var connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        await using var cmd = connection.CreateCommand();
        cmd.CommandText = "INSERT INTO RequestMatches (Id, ServiceRequestId, SkillOfferId, MatchedUtc) VALUES (@Id, @ServiceRequestId, @SkillOfferId, @MatchedUtc);";
        cmd.Parameters.AddWithValue("@Id", match.Id.ToString());
        cmd.Parameters.AddWithValue("@ServiceRequestId", match.ServiceRequestId.ToString());
        cmd.Parameters.AddWithValue("@SkillOfferId", match.SkillOfferId.ToString());
        cmd.Parameters.AddWithValue("@MatchedUtc", SqliteValueConverters.ToSqliteDateTime(match.MatchedUtc));
        await cmd.ExecuteNonQueryAsync(cancellationToken);

        return match;
    }

    public async Task<RequestMatch?> GetByRequestAndOfferAsync(Guid serviceRequestId, Guid skillOfferId, CancellationToken cancellationToken = default)
    {
        await using var connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        await using var cmd = connection.CreateCommand();
        cmd.CommandText = "SELECT Id, ServiceRequestId, SkillOfferId, MatchedUtc FROM RequestMatches WHERE ServiceRequestId = @ServiceRequestId AND SkillOfferId = @SkillOfferId;";
        cmd.Parameters.AddWithValue("@ServiceRequestId", serviceRequestId.ToString());
        cmd.Parameters.AddWithValue("@SkillOfferId", skillOfferId.ToString());

        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? Map(reader) : null;
    }

    public async Task<IReadOnlyList<RequestMatch>> ListByRequestAsync(Guid serviceRequestId, CancellationToken cancellationToken = default)
    {
        var results = new List<RequestMatch>();

        await using var connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var cmd = connection.CreateCommand();
        cmd.CommandText = "SELECT Id, ServiceRequestId, SkillOfferId, MatchedUtc FROM RequestMatches WHERE ServiceRequestId = @ServiceRequestId ORDER BY MatchedUtc DESC;";
        cmd.Parameters.AddWithValue("@ServiceRequestId", serviceRequestId.ToString());

        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            results.Add(Map(reader));
        }

        return results;
    }

    public async Task<IReadOnlyList<RequestMatch>> ListByVolunteerAsync(Guid volunteerId, CancellationToken cancellationToken = default)
    {
        var results = new List<RequestMatch>();

        await using var connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var cmd = connection.CreateCommand();
        cmd.CommandText = "SELECT rm.Id, rm.ServiceRequestId, rm.SkillOfferId, rm.MatchedUtc FROM RequestMatches rm INNER JOIN SkillOffers so ON so.Id = rm.SkillOfferId WHERE so.VolunteerId = @VolunteerId ORDER BY rm.MatchedUtc DESC;";
        cmd.Parameters.AddWithValue("@VolunteerId", volunteerId.ToString());

        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            results.Add(Map(reader));
        }

        return results;
    }

    private static RequestMatch Map(SqliteDataReader reader) => new()
    {
        Id = reader.ReadGuid("Id"),
        ServiceRequestId = reader.ReadGuid("ServiceRequestId"),
        SkillOfferId = reader.ReadGuid("SkillOfferId"),
        MatchedUtc = SqliteValueConverters.FromSqliteDateTime(reader.ReadString("MatchedUtc")),
    };
}
