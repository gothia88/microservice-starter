using Grpc.Core;
using MicroserviceStarter.Api.Grpc;
using MicroserviceStarter.Application.Abstractions.Messaging;
using MicroserviceStarter.Application.Products.GetById;

namespace MicroserviceStarter.Api.Services;

public sealed class ProductGrpcService(
    IQueryHandler<GetProductByIdQuery, ProductResponse> handler)
    : ProductService.ProductServiceBase
{
    public override async Task<GetProductReply> GetProduct(
        GetProductRequest request,
        ServerCallContext context)
    {
        if (!Guid.TryParse(request.Id, out Guid id))
        {
            throw new RpcException(new Status(StatusCode.InvalidArgument, "Invalid product id."));
        }

        var result = await handler.Handle(new GetProductByIdQuery(id), context.CancellationToken);

        if (result.IsFailure)
        {
            throw new RpcException(new Status(StatusCode.NotFound, result.Error.Description));
        }

        ProductResponse product = result.Value;

        return new GetProductReply
        {
            Id = product.Id.ToString(),
            Sku = product.Sku,
            Name = product.Name,
            Price = (double)product.Price,
            Stock = product.Stock,
        };
    }
}
