using Microsoft.Data.Sqlite;
using VolunteerBroker.Domain.Models;
using VolunteerBroker.Repositories.Abstractions;
using VolunteerBroker.Repositories.Contracts;
using VolunteerBroker.Repositories.Infrastructure;

namespace VolunteerBroker.Repositories.Repositories;

public sealed class VolunteeringActivityRepository(ISqliteConnectionFactory connectionFactory) : IVolunteeringActivityRepository
{
    public async Task<VolunteeringActivity> CreateAsync(VolunteeringActivity activity, CancellationToken cancellationToken = default)
    {
        await using var connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var cmd = connection.CreateCommand();
        cmd.CommandText = "INSERT INTO VolunteeringActivities (Id, VolunteerId, ServiceRequestId, SkillOfferId, Location, HoursDelivered, ActivityDateUtc, Notes) VALUES (@Id, @VolunteerId, @ServiceRequestId, @SkillOfferId, @Location, @HoursDelivered, @ActivityDateUtc, @Notes);";
        cmd.Parameters.AddWithValue("@Id", activity.Id.ToString());
        cmd.Parameters.AddWithValue("@VolunteerId", activity.VolunteerId.ToString());
        cmd.Parameters.AddWithValue("@ServiceRequestId", activity.ServiceRequestId?.ToString() ?? (object)DBNull.Value);
        cmd.Parameters.AddWithValue("@SkillOfferId", activity.SkillOfferId?.ToString() ?? (object)DBNull.Value);
        cmd.Parameters.AddWithValue("@Location", activity.Location);
        cmd.Parameters.AddWithValue("@HoursDelivered", activity.HoursDelivered);
        cmd.Parameters.AddWithValue("@ActivityDateUtc", SqliteValueConverters.ToSqliteDateTime(activity.ActivityDateUtc));
        cmd.Parameters.AddWithValue("@Notes", activity.Notes);
        await cmd.ExecuteNonQueryAsync(cancellationToken);
        return activity;
    }

    public async Task<VolunteeringActivity?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await using var connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var cmd = connection.CreateCommand();
        cmd.CommandText = "SELECT Id, VolunteerId, ServiceRequestId, SkillOfferId, Location, HoursDelivered, ActivityDateUtc, Notes FROM VolunteeringActivities WHERE Id = @Id;";
        cmd.Parameters.AddWithValue("@Id", id.ToString());
        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? Map(reader) : null;
    }

    public async Task<IReadOnlyList<VolunteeringActivity>> ListByVolunteerAsync(Guid volunteerId, CancellationToken cancellationToken = default)
    {
        var results = new List<VolunteeringActivity>();
        await using var connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var cmd = connection.CreateCommand();
        cmd.CommandText = "SELECT Id, VolunteerId, ServiceRequestId, SkillOfferId, Location, HoursDelivered, ActivityDateUtc, Notes FROM VolunteeringActivities WHERE VolunteerId = @VolunteerId ORDER BY ActivityDateUtc DESC;";
        cmd.Parameters.AddWithValue("@VolunteerId", volunteerId.ToString());
        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            results.Add(Map(reader));
        }

        return results;
    }

    private static VolunteeringActivity Map(SqliteDataReader reader) => new()
    {
        Id = reader.ReadGuid("Id"),
        VolunteerId = reader.ReadGuid("VolunteerId"),
        ServiceRequestId = reader.ReadNullableGuid("ServiceRequestId"),
        SkillOfferId = reader.ReadNullableGuid("SkillOfferId"),
        Location = reader.ReadString("Location"),
        HoursDelivered = reader.ReadDecimal("HoursDelivered"),
        ActivityDateUtc = SqliteValueConverters.FromSqliteDateTime(reader.ReadString("ActivityDateUtc")),
        Notes = reader.ReadString("Notes"),
    };
}
