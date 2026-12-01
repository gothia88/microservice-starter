using Asp.Versioning;
using Asp.Versioning.Builder;
using MicroserviceStarter.Api.Infrastructure;
using MicroserviceStarter.SharedKernel;
using MicroserviceStarter.Application.Abstractions.Messaging;
using MicroserviceStarter.Application.Products.Delete;
using MicroserviceStarter.Application.Products.GetById;
using MicroserviceStarter.Application.Products.List;
using MicroserviceStarter.Application.Products.Create;
using MicroserviceStarter.Application.Abstractions.Pagination;

namespace MicroserviceStarter.Api.Endpoints.Products;

public static class ProductEndpoints
{
    public static IEndpointRouteBuilder MapProductEndpoints(this IEndpointRouteBuilder app)
    {
        ApiVersionSet versionSet = app.NewApiVersionSet()
            .HasApiVersion(new ApiVersion(1, 0))
            .ReportApiVersions()
            .Build();

        RouteGroupBuilder group = app.MapGroup("/api/v{version:apiVersion}/products")
            .WithApiVersionSet(versionSet)
            .HasApiVersion(new ApiVersion(1, 0))
            .WithTags("Products");

        group.MapPost("/", async (
            CreateProductCommand command,
            ICommandHandler<CreateProductCommand, Guid> handler,
            CancellationToken cancellationToken) =>
        {
            Result<Guid> result = await handler.Handle(command, cancellationToken);

            return result.Match(id => Results.Created($"/api/v1/products/{id}", id), CustomResults.Problem);
        });

        group.MapGet("/", async (
            string? search,
            int? page,
            int? pageSize,
            IQueryHandler<ListProductsQuery, PagedList<ProductResponse>> handler,
            CancellationToken cancellationToken) =>
        {
            var query = new ListProductsQuery(search, page ?? 1, pageSize ?? 10);

            Result<PagedList<ProductResponse>> result = await handler.Handle(query, cancellationToken);

            return result.Match(Results.Ok, CustomResults.Problem);
        });

        group.MapGet("/{productId:guid}", async (
            Guid productId,
            IQueryHandler<GetProductByIdQuery, ProductResponse> handler,
            CancellationToken cancellationToken) =>
        {
            Result<ProductResponse> result = await handler.Handle(new GetProductByIdQuery(productId), cancellationToken);

            return result.Match(Results.Ok, CustomResults.Problem);
        });

        group.MapDelete("/{productId:guid}", async (
            Guid productId,
            ICommandHandler<DeleteProductCommand> handler,
            CancellationToken cancellationToken) =>
        {
            Result result = await handler.Handle(new DeleteProductCommand(productId), cancellationToken);

            return result.Match(() => Results.NoContent(), CustomResults.Problem);
        }).RequireAuthorization();

        return app;
    }
}
