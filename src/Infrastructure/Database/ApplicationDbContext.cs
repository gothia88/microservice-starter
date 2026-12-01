using MicroserviceStarter.Application.Abstractions.Data;
using MicroserviceStarter.Application.Abstractions.DomainEvents;
using MicroserviceStarter.Application.Persistence;
using MicroserviceStarter.Domain.Products;
using MicroserviceStarter.Infrastructure.Outbox;
using Microsoft.EntityFrameworkCore;

namespace MicroserviceStarter.Infrastructure.Database;

public sealed class ApplicationDbContext : DomainEventsDbContext, IApplicationDbContext
{
    public ApplicationDbContext(
        DbContextOptions<ApplicationDbContext> options,
        IDomainEventsDispatcher domainEventsDispatcher)
        : base(options, domainEventsDispatcher)
    {
    }

    public DbSet<Product> Products => Set<Product>();

    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("public");

        modelBuilder.Entity<OutboxMessage>(entity =>
        {
            entity.HasKey(m => m.Id);
            entity.Property(m => m.Type).HasMaxLength(500).IsRequired();
            entity.Property(m => m.Payload).HasColumnType("text").IsRequired();
            entity.Property(m => m.Error).HasMaxLength(2000);
            entity.HasIndex(m => m.ProcessedOnUtc);
        });

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);
    }
}
