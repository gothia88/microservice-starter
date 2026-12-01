using MicroserviceStarter.Domain.Products;
using Microsoft.EntityFrameworkCore;

namespace MicroserviceStarter.Application.Abstractions.Data;

public interface IApplicationDbContext
{
    DbSet<Product> Products { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
