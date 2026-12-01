using MassTransit;
using MicroserviceStarter.Application.Contracts;
using Microsoft.Extensions.Logging;

namespace MicroserviceStarter.Infrastructure.Messaging;

/// <summary>
/// Sample consumer for <see cref="ProductCreatedIntegrationEvent"/>. In a real
/// system this would typically live in a different service; here it demonstrates
/// the receive side of the bus.
/// </summary>
public sealed class ProductCreatedConsumer(ILogger<ProductCreatedConsumer> logger)
    : IConsumer<ProductCreatedIntegrationEvent>
{
    public Task Consume(ConsumeContext<ProductCreatedIntegrationEvent> context)
    {
        logger.LogInformation(
            "Consumed ProductCreatedIntegrationEvent: {ProductId} ({Sku})",
            context.Message.ProductId,
            context.Message.Sku);

        return Task.CompletedTask;
    }
}
