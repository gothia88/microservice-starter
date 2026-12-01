using MicroserviceStarter.Application.Abstractions.Messaging;

namespace MicroserviceStarter.Application.Products.GetById;

public sealed record GetProductByIdQuery(Guid ProductId) : IQuery<ProductResponse>;
