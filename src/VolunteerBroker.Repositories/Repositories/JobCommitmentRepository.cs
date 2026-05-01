using Microsoft.Data.Sqlite;
using VolunteerBroker.Domain.Models;
using VolunteerBroker.Repositories.Abstractions;
using VolunteerBroker.Repositories.Contracts;
using VolunteerBroker.Repositories.Infrastructure;

namespace VolunteerBroker.Repositories.Repositories;

public sealed class JobCommitmentRepository(ISqliteConnectionFactory connectionFactory) : IJobCommitmentRepository
{
    public async Task<JobCommitment> CreateAsync(JobCommitment commitment, CancellationToken cancellationToken = default)
    {
        await using var connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var cmd = connection.CreateCommand();
        cmd.CommandText = "INSERT INTO JobCommitments (Id, JobId, VolunteerId, ElectionType, CommittedHoursPerWeek, CommittedTaskScope, Status, CreatedUtc) VALUES (@Id, @JobId, @VolunteerId, @ElectionType, @CommittedHoursPerWeek, @CommittedTaskScope, @Status, @CreatedUtc);";
        BindParameters(cmd, commitment);
        await cmd.ExecuteNonQueryAsync(cancellationToken);
        return commitment;
    }

    public async Task<JobCommitment?> GetByJobAndVolunteerAsync(Guid jobId, Guid volunteerId, CancellationToken cancellationToken = default)
    {
        await using var connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var cmd = connection.CreateCommand();
        cmd.CommandText = "SELECT Id, JobId, VolunteerId, ElectionType, CommittedHoursPerWeek, CommittedTaskScope, Status, CreatedUtc FROM JobCommitments WHERE JobId = @JobId AND VolunteerId = @VolunteerId;";
        cmd.Parameters.AddWithValue("@JobId", jobId.ToString());
        cmd.Parameters.AddWithValue("@VolunteerId", volunteerId.ToString());
        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? Map(reader) : null;
    }

    public async Task<IReadOnlyList<JobCommitment>> ListByJobAsync(Guid jobId, CancellationToken cancellationToken = default)
    {
        var results = new List<JobCommitment>();
        await using var connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var cmd = connection.CreateCommand();
        cmd.CommandText = "SELECT Id, JobId, VolunteerId, ElectionType, CommittedHoursPerWeek, CommittedTaskScope, Status, CreatedUtc FROM JobCommitments WHERE JobId = @JobId ORDER BY CreatedUtc DESC;";
        cmd.Parameters.AddWithValue("@JobId", jobId.ToString());
        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            results.Add(Map(reader));
        }

        return results;
    }

    public async Task<IReadOnlyList<JobCommitment>> ListByVolunteerAsync(Guid volunteerId, CancellationToken cancellationToken = default)
    {
        var results = new List<JobCommitment>();
        await using var connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var cmd = connection.CreateCommand();
        cmd.CommandText = "SELECT Id, JobId, VolunteerId, ElectionType, CommittedHoursPerWeek, CommittedTaskScope, Status, CreatedUtc FROM JobCommitments WHERE VolunteerId = @VolunteerId ORDER BY CreatedUtc DESC;";
        cmd.Parameters.AddWithValue("@VolunteerId", volunteerId.ToString());
        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            results.Add(Map(reader));
        }

        return results;
    }

    private static void BindParameters(SqliteCommand cmd, JobCommitment commitment)
    {
        cmd.Parameters.AddWithValue("@Id", commitment.Id.ToString());
        cmd.Parameters.AddWithValue("@JobId", commitment.JobId.ToString());
        cmd.Parameters.AddWithValue("@VolunteerId", commitment.VolunteerId.ToString());
        cmd.Parameters.AddWithValue("@ElectionType", commitment.ElectionType);
        cmd.Parameters.AddWithValue("@CommittedHoursPerWeek", commitment.CommittedHoursPerWeek ?? (object)DBNull.Value);
        cmd.Parameters.AddWithValue("@CommittedTaskScope", commitment.CommittedTaskScope ?? (object)DBNull.Value);
        cmd.Parameters.AddWithValue("@Status", commitment.Status);
        cmd.Parameters.AddWithValue("@CreatedUtc", SqliteValueConverters.ToSqliteDateTime(commitment.CreatedUtc));
    }

    private static JobCommitment Map(SqliteDataReader reader) => new()
    {
        Id = reader.ReadGuid("Id"),
        JobId = reader.ReadGuid("JobId"),
        VolunteerId = reader.ReadGuid("VolunteerId"),
        ElectionType = reader.ReadString("ElectionType"),
        CommittedHoursPerWeek = reader.IsDBNull(reader.GetOrdinal("CommittedHoursPerWeek")) ? null : reader.ReadDecimal("CommittedHoursPerWeek"),
        CommittedTaskScope = reader.IsDBNull(reader.GetOrdinal("CommittedTaskScope")) ? null : reader.ReadString("CommittedTaskScope"),
        Status = reader.ReadString("Status"),
        CreatedUtc = SqliteValueConverters.FromSqliteDateTime(reader.ReadString("CreatedUtc")),
    };
}
