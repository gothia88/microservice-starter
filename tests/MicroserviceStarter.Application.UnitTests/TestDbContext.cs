using MicroserviceStarter.Application.Abstractions.Data;
using MicroserviceStarter.Domain.Products;
using Microsoft.EntityFrameworkCore;

namespace MicroserviceStarter.Application.UnitTests;

internal sealed class TestDbContext(DbContextOptions<TestDbContext> options)
    : DbContext(options), IApplicationDbContext
{
    public DbSet<Product> Products => Set<Product>();
}
