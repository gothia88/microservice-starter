using MicroserviceStarter.SharedKernel;

namespace MicroserviceStarter.Domain.Products;

public static class ProductErrors
{
    public static Error NotFound(Guid productId) =>
        Error.NotFound("Products.NotFound", $"Product with Id = '{productId}' was not found.");

    public static Error SkuAlreadyExists(string sku) =>
        Error.Conflict("Products.SkuAlreadyExists", $"A product with SKU '{sku}' already exists.");
}
