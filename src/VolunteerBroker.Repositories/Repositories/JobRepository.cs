using Microsoft.Data.Sqlite;
using VolunteerBroker.Domain.Models;
using VolunteerBroker.Repositories.Abstractions;
using VolunteerBroker.Repositories.Contracts;
using VolunteerBroker.Repositories.Infrastructure;

namespace VolunteerBroker.Repositories.Repositories;

public sealed class JobRepository(ISqliteConnectionFactory connectionFactory) : IJobRepository
{
    public async Task<Job> CreateAsync(Job job, CancellationToken cancellationToken = default)
    {
        await using var connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var cmd = connection.CreateCommand();
        cmd.CommandText = "INSERT INTO Jobs (Id, RequestorType, RequestorName, RequestorContact, OrganisationId, LegacyServiceRequestId, Title, Description, HoursPerWeek, TaskDefinition, StartUtc, EndUtc, Status, CreatedUtc) VALUES (@Id, @RequestorType, @RequestorName, @RequestorContact, @OrganisationId, @LegacyServiceRequestId, @Title, @Description, @HoursPerWeek, @TaskDefinition, @StartUtc, @EndUtc, @Status, @CreatedUtc);";
        BindParameters(cmd, job);
        await cmd.ExecuteNonQueryAsync(cancellationToken);
        return job;
    }

    public async Task<Job?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await using var connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var cmd = connection.CreateCommand();
        cmd.CommandText = "SELECT Id, RequestorType, RequestorName, RequestorContact, OrganisationId, LegacyServiceRequestId, Title, Description, HoursPerWeek, TaskDefinition, StartUtc, EndUtc, Status, CreatedUtc FROM Jobs WHERE Id = @Id;";
        cmd.Parameters.AddWithValue("@Id", id.ToString());
        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? Map(reader) : null;
    }

    public async Task<Job?> GetByLegacyServiceRequestIdAsync(Guid serviceRequestId, CancellationToken cancellationToken = default)
    {
        await using var connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var cmd = connection.CreateCommand();
        cmd.CommandText = "SELECT Id, RequestorType, RequestorName, RequestorContact, OrganisationId, LegacyServiceRequestId, Title, Description, HoursPerWeek, TaskDefinition, StartUtc, EndUtc, Status, CreatedUtc FROM Jobs WHERE LegacyServiceRequestId = @LegacyServiceRequestId;";
        cmd.Parameters.AddWithValue("@LegacyServiceRequestId", serviceRequestId.ToString());
        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? Map(reader) : null;
    }

    public async Task<IReadOnlyList<Job>> ListAvailableAsync(DateTime asOfUtc, CancellationToken cancellationToken = default)
    {
        var results = new List<Job>();
        await using var connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var cmd = connection.CreateCommand();
        cmd.CommandText = "SELECT Id, RequestorType, RequestorName, RequestorContact, OrganisationId, LegacyServiceRequestId, Title, Description, HoursPerWeek, TaskDefinition, StartUtc, EndUtc, Status, CreatedUtc FROM Jobs WHERE Status = 'Open' AND StartUtc <= @AsOfUtc AND (EndUtc IS NULL OR EndUtc >= @AsOfUtc) ORDER BY StartUtc ASC;";
        cmd.Parameters.AddWithValue("@AsOfUtc", SqliteValueConverters.ToSqliteDateTime(asOfUtc));
        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            results.Add(Map(reader));
        }

        return results;
    }

    public async Task<IReadOnlyList<Job>> ListByOrganisationAsync(Guid organisationId, CancellationToken cancellationToken = default)
    {
        var results = new List<Job>();
        await using var connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var cmd = connection.CreateCommand();
        cmd.CommandText = "SELECT Id, RequestorType, RequestorName, RequestorContact, OrganisationId, LegacyServiceRequestId, Title, Description, HoursPerWeek, TaskDefinition, StartUtc, EndUtc, Status, CreatedUtc FROM Jobs WHERE OrganisationId = @OrganisationId ORDER BY CreatedUtc DESC;";
        cmd.Parameters.AddWithValue("@OrganisationId", organisationId.ToString());
        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            results.Add(Map(reader));
        }

        return results;
    }

    public async Task<bool> UpdateAsync(Job job, CancellationToken cancellationToken = default)
    {
        await using var connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var cmd = connection.CreateCommand();
        cmd.CommandText = "UPDATE Jobs SET RequestorType = @RequestorType, RequestorName = @RequestorName, RequestorContact = @RequestorContact, OrganisationId = @OrganisationId, LegacyServiceRequestId = @LegacyServiceRequestId, Title = @Title, Description = @Description, HoursPerWeek = @HoursPerWeek, TaskDefinition = @TaskDefinition, StartUtc = @StartUtc, EndUtc = @EndUtc, Status = @Status WHERE Id = @Id;";
        BindParameters(cmd, job);
        return await cmd.ExecuteNonQueryAsync(cancellationToken) > 0;
    }

    private static void BindParameters(SqliteCommand cmd, Job job)
    {
        cmd.Parameters.AddWithValue("@Id", job.Id.ToString());
        cmd.Parameters.AddWithValue("@RequestorType", job.RequestorType);
        cmd.Parameters.AddWithValue("@RequestorName", job.RequestorName);
        cmd.Parameters.AddWithValue("@RequestorContact", job.RequestorContact);
        cmd.Parameters.AddWithValue("@OrganisationId", job.OrganisationId?.ToString() ?? (object)DBNull.Value);
        cmd.Parameters.AddWithValue("@LegacyServiceRequestId", job.LegacyServiceRequestId?.ToString() ?? (object)DBNull.Value);
        cmd.Parameters.AddWithValue("@Title", job.Title);
        cmd.Parameters.AddWithValue("@Description", job.Description);
        cmd.Parameters.AddWithValue("@HoursPerWeek", job.HoursPerWeek ?? (object)DBNull.Value);
        cmd.Parameters.AddWithValue("@TaskDefinition", job.TaskDefinition ?? (object)DBNull.Value);
        cmd.Parameters.AddWithValue("@StartUtc", SqliteValueConverters.ToSqliteDateTime(job.StartUtc));
        cmd.Parameters.AddWithValue("@EndUtc", job.EndUtc.HasValue ? SqliteValueConverters.ToSqliteDateTime(job.EndUtc.Value) : (object)DBNull.Value);
        cmd.Parameters.AddWithValue("@Status", job.Status);
        cmd.Parameters.AddWithValue("@CreatedUtc", SqliteValueConverters.ToSqliteDateTime(job.CreatedUtc));
    }

    private static Job Map(SqliteDataReader reader) => new()
    {
        Id = reader.ReadGuid("Id"),
        RequestorType = reader.ReadString("RequestorType"),
        RequestorName = reader.ReadString("RequestorName"),
        RequestorContact = reader.ReadString("RequestorContact"),
        OrganisationId = reader.ReadNullableGuid("OrganisationId"),
        LegacyServiceRequestId = reader.ReadNullableGuid("LegacyServiceRequestId"),
        Title = reader.ReadString("Title"),
        Description = reader.ReadString("Description"),
        HoursPerWeek = reader.IsDBNull(reader.GetOrdinal("HoursPerWeek")) ? null : reader.ReadDecimal("HoursPerWeek"),
        TaskDefinition = reader.IsDBNull(reader.GetOrdinal("TaskDefinition")) ? null : reader.ReadString("TaskDefinition"),
        StartUtc = SqliteValueConverters.FromSqliteDateTime(reader.ReadString("StartUtc")),
        EndUtc = reader.IsDBNull(reader.GetOrdinal("EndUtc")) ? null : SqliteValueConverters.FromSqliteDateTime(reader.ReadString("EndUtc")),
        Status = reader.ReadString("Status"),
        CreatedUtc = SqliteValueConverters.FromSqliteDateTime(reader.ReadString("CreatedUtc")),
    };
}
