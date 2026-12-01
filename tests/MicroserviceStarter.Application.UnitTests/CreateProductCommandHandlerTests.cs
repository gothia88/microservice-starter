using MicroserviceStarter.Application.Abstractions.Messaging;
using MicroserviceStarter.Application.Contracts;
using MicroserviceStarter.Application.Products.Create;
using MicroserviceStarter.Domain.Products;
using MicroserviceStarter.SharedKernel;
using Microsoft.EntityFrameworkCore;
using NSubstitute;
using Shouldly;
using Xunit;

namespace MicroserviceStarter.Application.UnitTests;

public class CreateProductCommandHandlerTests
{
    [Fact]
    public async Task Handle_ShouldCreateProduct_AndPublishIntegrationEvent()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<TestDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        await using var context = new TestDbContext(options);
        IEventBus eventBus = Substitute.For<IEventBus>();
        IDateTimeProvider dateTimeProvider = Substitute.For<IDateTimeProvider>();
        dateTimeProvider.UtcNow.Returns(new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));

        var handler = new CreateProductCommandHandler(context, dateTimeProvider, eventBus);
        var command = new CreateProductCommand("SKU-1", "Widget", "A widget", 9.99m, Currency.USD, 10);

        // Act
        Result<Guid> result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        (await context.Products.CountAsync()).ShouldBe(1);

        await eventBus.Received(1)
            .PublishAsync(Arg.Is<ProductCreatedIntegrationEvent>(e => e.Sku == "SKU-1"), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_ShouldFail_WhenSkuAlreadyExists()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<TestDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        await using var context = new TestDbContext(options);
        context.Products.Add(new Product { Id = Guid.NewGuid(), Sku = "SKU-1", Name = "Existing" });
        await context.SaveChangesAsync();

        IEventBus eventBus = Substitute.For<IEventBus>();
        IDateTimeProvider dateTimeProvider = Substitute.For<IDateTimeProvider>();

        var handler = new CreateProductCommandHandler(context, dateTimeProvider, eventBus);
        var command = new CreateProductCommand("SKU-1", "Widget", null, 9.99m, Currency.USD, 10);

        // Act
        Result<Guid> result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe("Products.SkuAlreadyExists");
    }
}
