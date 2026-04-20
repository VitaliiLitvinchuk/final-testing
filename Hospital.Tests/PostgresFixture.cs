using Hospital.Data;
using Microsoft.EntityFrameworkCore;
using Testcontainers.PostgreSql;
using DotNet.Testcontainers.Configurations;
using Xunit;

namespace Hospital.Tests;

public class PostgresFixture : IAsyncLifetime
{
    public PostgreSqlContainer Container { get; } = new PostgreSqlBuilder()
        .WithImage("postgres:16-alpine")
        .WithDatabase("hospitaldb_test")
        .WithUsername("postgres")
        .WithPassword("postgres")
        .Build();

    public async ValueTask InitializeAsync()
    {
        await Container.StartAsync();
        
        // Wait a bit and ensure connectivity
        var retryCount = 5;
        while (retryCount > 0)
        {
            try
            {
                using var context = CreateDbContext();
                await context.Database.CanConnectAsync();
                break;
            }
            catch
            {
                retryCount--;
                if (retryCount == 0) throw;
                await Task.Delay(2000);
            }
        }
    }

    public async ValueTask DisposeAsync() => await Container.DisposeAsync();

    public AppDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(Container.GetConnectionString())
            .Options;

        return new AppDbContext(options);
    }

    public async Task CleanDatabaseAsync()
    {
        using var context = CreateDbContext();
        await context.Database.EnsureCreatedAsync();
        
        // Use a safer truncate that doesn't fail if tables are empty or missing (though EnsureCreated ensures they exist)
        await context.Database.ExecuteSqlRawAsync(
            "TRUNCATE TABLE \"MedicalRecords\", \"Doctors\", \"Patients\" RESTART IDENTITY CASCADE;");
    }
}

[CollectionDefinition("Postgres")]
public class PostgresCollection : ICollectionFixture<PostgresFixture>
{
}
