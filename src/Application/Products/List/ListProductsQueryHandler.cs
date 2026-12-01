using MicroserviceStarter.Application.Abstractions.Data;
using MicroserviceStarter.Application.Abstractions.Messaging;
using MicroserviceStarter.Application.Abstractions.Pagination;
using MicroserviceStarter.Application.Products.GetById;
using MicroserviceStarter.SharedKernel;

namespace MicroserviceStarter.Application.Products.List;

internal sealed class ListProductsQueryHandler(IApplicationDbContext context)
    : IQueryHandler<ListProductsQuery, PagedList<ProductResponse>>
{
    public async Task<Result<PagedList<ProductResponse>>> Handle(ListProductsQuery query, CancellationToken cancellationToken)
    {
        IQueryable<ProductResponse> products = context.Products
            .Where(p =>
                string.IsNullOrWhiteSpace(query.Search) ||
                p.Name.Contains(query.Search) ||
                p.Sku.Contains(query.Search))
            .OrderBy(p => p.Name)
            .Select(p => new ProductResponse(
                p.Id, p.Sku, p.Name, p.Description, p.Price, p.Currency, p.Stock, p.IsActive, p.CreatedAt));

        PagedList<ProductResponse> paged = await PagedList<ProductResponse>.CreateAsync(
            products, query.Page, query.PageSize, cancellationToken);

        return paged;
    }
}
