using MicroserviceStarter.SharedKernel;

namespace MicroserviceStarter.Domain.Products;

public sealed record ProductCreatedDomainEvent(Guid ProductId) : IDomainEvent;
