using MicroserviceStarter.Application.Abstractions.DomainEvents;
using MicroserviceStarter.SharedKernel;
using Microsoft.EntityFrameworkCore;

namespace MicroserviceStarter.Application.Persistence;

public abstract class DomainEventsDbContext : DbContext
{
    private readonly IDomainEventsDispatcher _domainEventsDispatcher;

    protected DomainEventsDbContext(
        DbContextOptions options,
        IDomainEventsDispatcher domainEventsDispatcher)
        : base(options)
    {
        _domainEventsDispatcher = domainEventsDispatcher;
    }

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        List<IDomainEvent> domainEvents = ExtractDomainEvents();

        int result = await base.SaveChangesAsync(cancellationToken);

        await _domainEventsDispatcher.DispatchAsync(domainEvents, cancellationToken);

        return result;
    }

    private List<IDomainEvent> ExtractDomainEvents()
    {
        return ChangeTracker
            .Entries<Entity>()
            .Select(entry => entry.Entity)
            .SelectMany(entity =>
            {
                IReadOnlyCollection<IDomainEvent> domainEvents = entity.DomainEvents;

                entity.ClearDomainEvents();

                return domainEvents;
            })
            .ToList();
    }
}
