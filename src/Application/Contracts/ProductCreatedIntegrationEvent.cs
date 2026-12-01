namespace MicroserviceStarter.Application.Contracts;

public sealed record ProductCreatedIntegrationEvent(
    Guid ProductId,
    string Sku,
    string Name,
    decimal Price,
    DateTime OccurredOnUtc);
