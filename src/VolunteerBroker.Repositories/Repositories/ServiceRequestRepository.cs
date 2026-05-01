using Microsoft.Data.Sqlite;
using VolunteerBroker.Domain.Models;
using VolunteerBroker.Repositories.Abstractions;
using VolunteerBroker.Repositories.Contracts;
using VolunteerBroker.Repositories.Infrastructure;

namespace VolunteerBroker.Repositories.Repositories;

public sealed class ServiceRequestRepository(ISqliteConnectionFactory connectionFactory) : IServiceRequestRepository
{
    public async Task<ServiceRequest> CreateAsync(ServiceRequest request, CancellationToken cancellationToken = default)
    {
        await using var connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var cmd = connection.CreateCommand();
        cmd.CommandText = "INSERT INTO ServiceRequests (Id, OrganisationId, RequesterName, RequesterContact, BeneficiaryName, ServiceType, Description, HoursRequestedPerWeek, Status, CreatedUtc) VALUES (@Id, @OrganisationId, @RequesterName, @RequesterContact, @BeneficiaryName, @ServiceType, @Description, @HoursRequestedPerWeek, @Status, @CreatedUtc);";
        cmd.Parameters.AddWithValue("@Id", request.Id.ToString());
        cmd.Parameters.AddWithValue("@OrganisationId", request.OrganisationId?.ToString() ?? (object)DBNull.Value);
        cmd.Parameters.AddWithValue("@RequesterName", request.RequesterName);
        cmd.Parameters.AddWithValue("@RequesterContact", request.RequesterContact);
        cmd.Parameters.AddWithValue("@BeneficiaryName", request.BeneficiaryName);
        cmd.Parameters.AddWithValue("@ServiceType", request.ServiceType);
        cmd.Parameters.AddWithValue("@Description", request.Description);
        cmd.Parameters.AddWithValue("@HoursRequestedPerWeek", request.HoursRequestedPerWeek);
        cmd.Parameters.AddWithValue("@Status", request.Status);
        cmd.Parameters.AddWithValue("@CreatedUtc", SqliteValueConverters.ToSqliteDateTime(request.CreatedUtc));
        await cmd.ExecuteNonQueryAsync(cancellationToken);
        return request;
    }

    public async Task<ServiceRequest?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await using var connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var cmd = connection.CreateCommand();
        cmd.CommandText = "SELECT Id, OrganisationId, RequesterName, RequesterContact, BeneficiaryName, ServiceType, Description, HoursRequestedPerWeek, Status, CreatedUtc FROM ServiceRequests WHERE Id = @Id;";
        cmd.Parameters.AddWithValue("@Id", id.ToString());
        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? Map(reader) : null;
    }

    public async Task<IReadOnlyList<ServiceRequest>> ListAsync(CancellationToken cancellationToken = default)
    {
        var results = new List<ServiceRequest>();
        await using var connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var cmd = connection.CreateCommand();
        cmd.CommandText = "SELECT Id, OrganisationId, RequesterName, RequesterContact, BeneficiaryName, ServiceType, Description, HoursRequestedPerWeek, Status, CreatedUtc FROM ServiceRequests ORDER BY CreatedUtc DESC;";
        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            results.Add(Map(reader));
        }

        return results;
    }

    public async Task<bool> UpdateAsync(ServiceRequest request, CancellationToken cancellationToken = default)
    {
        await using var connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var cmd = connection.CreateCommand();
        cmd.CommandText = "UPDATE ServiceRequests SET RequesterName = @RequesterName, RequesterContact = @RequesterContact, BeneficiaryName = @BeneficiaryName, ServiceType = @ServiceType, Description = @Description, HoursRequestedPerWeek = @HoursRequestedPerWeek, Status = @Status WHERE Id = @Id;";
        cmd.Parameters.AddWithValue("@Id", request.Id.ToString());
        cmd.Parameters.AddWithValue("@RequesterName", request.RequesterName);
        cmd.Parameters.AddWithValue("@RequesterContact", request.RequesterContact);
        cmd.Parameters.AddWithValue("@BeneficiaryName", request.BeneficiaryName);
        cmd.Parameters.AddWithValue("@ServiceType", request.ServiceType);
        cmd.Parameters.AddWithValue("@Description", request.Description);
        cmd.Parameters.AddWithValue("@HoursRequestedPerWeek", request.HoursRequestedPerWeek);
        cmd.Parameters.AddWithValue("@Status", request.Status);
        return await cmd.ExecuteNonQueryAsync(cancellationToken) > 0;
    }

    private static ServiceRequest Map(SqliteDataReader reader) => new()
    {
        Id = reader.ReadGuid("Id"),
        OrganisationId = reader.ReadNullableGuid("OrganisationId"),
        RequesterName = reader.ReadString("RequesterName"),
        RequesterContact = reader.ReadString("RequesterContact"),
        BeneficiaryName = reader.ReadString("BeneficiaryName"),
        ServiceType = reader.ReadString("ServiceType"),
        Description = reader.ReadString("Description"),
        HoursRequestedPerWeek = reader.ReadDecimal("HoursRequestedPerWeek"),
        Status = reader.ReadString("Status"),
        CreatedUtc = SqliteValueConverters.FromSqliteDateTime(reader.ReadString("CreatedUtc")),
    };
}
