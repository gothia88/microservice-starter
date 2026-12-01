using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace MicroserviceStarter.IntegrationTests;

public sealed class IntegrationTestWebAppFactory(PostgresContainerFixture fixture)
    : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(
            new Dictionary<string, string?>
            {
                ["ConnectionStrings:Database"] = fixture.Container.GetConnectionString(),
                ["ConnectionStrings:Redis"] = "",
                ["Messaging:Transport"] = "InMemory",
            }));

        builder.UseEnvironment("Development");
    }
}
