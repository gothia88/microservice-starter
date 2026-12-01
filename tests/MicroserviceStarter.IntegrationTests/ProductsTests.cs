using System.Net;
using System.Net.Http.Json;
using MicroserviceStarter.Infrastructure.Database;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Xunit;

namespace MicroserviceStarter.IntegrationTests;

[Collection(IntegrationTestCollection.Name)]
public sealed class ProductsTests : IAsyncLifetime
{
    private readonly IntegrationTestWebAppFactory _factory;
    private readonly HttpClient _client;

    public ProductsTests(PostgresContainerFixture fixture)
    {
        _factory = new IntegrationTestWebAppFactory(fixture);
        _client = _factory.CreateClient();
    }

    public async Task InitializeAsync()
    {
        using IServiceScope scope = _factory.Services.CreateScope();
        ApplicationDbContext db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await db.Database.EnsureCreatedAsync();
    }

    public Task DisposeAsync()
    {
        _client.Dispose();
        _factory.Dispose();
        return Task.CompletedTask;
    }

    [Fact]
    public async Task CreateProduct_ThenGetById_ShouldSucceed()
    {
        // Act
        HttpResponseMessage create = await _client.PostAsJsonAsync("/api/v1/products", new
        {
            sku = "SKU-1",
            name = "Widget",
            description = (string?)null,
            price = 9.99m,
            currency = 0,
            stock = 10
        });

        create.StatusCode.ShouldBe(HttpStatusCode.Created);
        Uri location = create.Headers.Location!;
        location.ShouldNotBeNull();

        HttpResponseMessage get = await _client.GetAsync(location);

        get.StatusCode.ShouldBe(HttpStatusCode.OK);
    }
}
