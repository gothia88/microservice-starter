using Testcontainers.PostgreSql;
using Xunit;

namespace MicroserviceStarter.IntegrationTests;

public sealed class PostgresContainerFixture : IAsyncLifetime
{
    public PostgreSqlContainer Container { get; } = new PostgreSqlBuilder("postgres:16")
        .WithDatabase("starter_test")
        .WithUsername("postgres")
        .WithPassword("postgres")
        .Build();

    public Task InitializeAsync() => Container.StartAsync();

    public async Task DisposeAsync() => await Container.DisposeAsync();
}

[CollectionDefinition(Name)]
public sealed class IntegrationTestCollection : ICollectionFixture<PostgresContainerFixture>
{
    public const string Name = "IntegrationTests";
}
