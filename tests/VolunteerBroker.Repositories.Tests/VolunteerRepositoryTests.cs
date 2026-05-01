using VolunteerBroker.Domain.Models;
using VolunteerBroker.Repositories.Repositories;
using VolunteerBroker.Repositories.Tests.Infrastructure;

namespace VolunteerBroker.Repositories.Tests;

public sealed class VolunteerRepositoryTests
{
    [Fact]
    public async Task CreateGetAndUpdateAsync_Works()
    {
        await using var db = new SqliteTestDatabase();
        await db.InitializeAsync();

        var repository = new VolunteerRepository(db.ConnectionFactory);
        var now = DateTime.UtcNow;

        var volunteer = new Volunteer
        {
            Id = Guid.NewGuid(),
            DisplayName = "Taylor Reed",
            Email = "taylor@example.test",
            Phone = "+44-555-0100",
            HomeLocation = "Liverpool",
            CreatedUtc = now,
        };

        await repository.CreateAsync(volunteer);

        var loaded = await repository.GetByIdAsync(volunteer.Id);
        Assert.NotNull(loaded);
        Assert.Equal("Taylor Reed", loaded.DisplayName);

        var updated = new Volunteer
        {
            Id = loaded.Id,
            DisplayName = "Taylor R.",
            Email = loaded.Email,
            Phone = loaded.Phone,
            HomeLocation = "Leeds",
            CreatedUtc = loaded.CreatedUtc,
        };

        var result = await repository.UpdateAsync(updated);

        Assert.True(result);
        var reloaded = await repository.GetByIdAsync(volunteer.Id);
        Assert.NotNull(reloaded);
        Assert.Equal("Taylor R.", reloaded.DisplayName);
        Assert.Equal("Leeds", reloaded.HomeLocation);
    }
}
