using MicroserviceStarter.Application.Abstractions.Caching;
using MicroserviceStarter.Application.Abstractions.Data;
using MicroserviceStarter.Application.Abstractions.Messaging;
using MicroserviceStarter.Domain.Products;
using MicroserviceStarter.SharedKernel;
using Microsoft.EntityFrameworkCore;

namespace MicroserviceStarter.Application.Products.GetById;

internal sealed class GetProductByIdQueryHandler(
    IApplicationDbContext context,
    ICacheService cacheService)
    : IQueryHandler<GetProductByIdQuery, ProductResponse>
{
    public async Task<Result<ProductResponse>> Handle(GetProductByIdQuery query, CancellationToken cancellationToken)
    {
        Product? product = await cacheService.GetOrCreateAsync(
            $"product:{query.ProductId}",
            async token => await context.Products
                .SingleOrDefaultAsync(p => p.Id == query.ProductId, token),
            TimeSpan.FromMinutes(5),
            cancellationToken);

        if (product is null)
        {
            return Result.Failure<ProductResponse>(ProductErrors.NotFound(query.ProductId));
        }

        return new ProductResponse(
            product.Id,
            product.Sku,
            product.Name,
            product.Description,
            product.Price,
            product.Currency,
            product.Stock,
            product.IsActive,
            product.CreatedAt);
    }
}
