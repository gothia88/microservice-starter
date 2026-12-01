using MicroserviceStarter.Application.Abstractions.Messaging;
using MicroserviceStarter.Application.Abstractions.Pagination;
using MicroserviceStarter.Application.Products.GetById;

namespace MicroserviceStarter.Application.Products.List;

public sealed record ListProductsQuery(
    string? Search = null,
    int Page = 1,
    int PageSize = 10) : IQuery<PagedList<ProductResponse>>;
