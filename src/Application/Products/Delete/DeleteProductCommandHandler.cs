using MicroserviceStarter.Application.Abstractions.Caching;
using MicroserviceStarter.Application.Abstractions.Data;
using MicroserviceStarter.Application.Abstractions.Messaging;
using MicroserviceStarter.Domain.Products;
using MicroserviceStarter.SharedKernel;
using Microsoft.EntityFrameworkCore;

namespace MicroserviceStarter.Application.Products.Delete;

internal sealed class DeleteProductCommandHandler(
    IApplicationDbContext context,
    ICacheService cacheService)
    : ICommandHandler<DeleteProductCommand>
{
    public async Task<Result> Handle(DeleteProductCommand command, CancellationToken cancellationToken)
    {
        Product? product = await context.Products
            .SingleOrDefaultAsync(p => p.Id == command.ProductId, cancellationToken);

        if (product is null)
        {
            return Result.Failure(ProductErrors.NotFound(command.ProductId));
        }

        context.Products.Remove(product);

        await context.SaveChangesAsync(cancellationToken);

        await cacheService.RemoveAsync($"product:{command.ProductId}", cancellationToken);

        return Result.Success();
    }
}
