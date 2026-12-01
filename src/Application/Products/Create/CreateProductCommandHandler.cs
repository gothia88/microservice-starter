using MicroserviceStarter.Application.Abstractions.Data;
using MicroserviceStarter.Application.Abstractions.Messaging;
using MicroserviceStarter.Application.Contracts;
using MicroserviceStarter.Domain.Products;
using MicroserviceStarter.SharedKernel;
using Microsoft.EntityFrameworkCore;

namespace MicroserviceStarter.Application.Products.Create;

internal sealed class CreateProductCommandHandler(
    IApplicationDbContext context,
    IDateTimeProvider dateTimeProvider,
    IEventBus eventBus)
    : ICommandHandler<CreateProductCommand, Guid>
{
    public async Task<Result<Guid>> Handle(CreateProductCommand command, CancellationToken cancellationToken)
    {
        bool exists = await context.Products
            .AnyAsync(p => p.Sku == command.Sku, cancellationToken);

        if (exists)
        {
            return Result.Failure<Guid>(ProductErrors.SkuAlreadyExists(command.Sku));
        }

        var product = new Product
        {
            Id = Guid.NewGuid(),
            Sku = command.Sku,
            Name = command.Name,
            Description = command.Description,
            Price = command.Price,
            Currency = command.Currency,
            Stock = command.Stock,
            IsActive = true,
            CreatedAt = dateTimeProvider.UtcNow,
        };

        product.Raise(new ProductCreatedDomainEvent(product.Id));

        context.Products.Add(product);

        // Stage the integration event in the transactional outbox; it is committed
        // atomically with the product and published by the outbox processor.
        await eventBus.PublishAsync(
            new ProductCreatedIntegrationEvent(
                product.Id, product.Sku, product.Name, product.Price, dateTimeProvider.UtcNow),
            cancellationToken);

        await context.SaveChangesAsync(cancellationToken);

        return product.Id;
    }
}
