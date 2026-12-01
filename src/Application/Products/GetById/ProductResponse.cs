using MicroserviceStarter.Domain.Products;

namespace MicroserviceStarter.Application.Products.GetById;

public sealed record ProductResponse(
    Guid Id,
    string Sku,
    string Name,
    string? Description,
    decimal Price,
    Currency Currency,
    int Stock,
    bool IsActive,
    DateTime CreatedAt);
