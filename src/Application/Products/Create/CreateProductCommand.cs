using MicroserviceStarter.Application.Abstractions.Messaging;
using MicroserviceStarter.Domain.Products;

namespace MicroserviceStarter.Application.Products.Create;

public sealed record CreateProductCommand(
    string Sku,
    string Name,
    string? Description,
    decimal Price,
    Currency Currency,
    int Stock) : ICommand<Guid>;
