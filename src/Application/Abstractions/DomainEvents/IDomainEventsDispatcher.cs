using MicroserviceStarter.SharedKernel;

namespace MicroserviceStarter.Application.Abstractions.DomainEvents;

public interface IDomainEventsDispatcher
{
    Task DispatchAsync(IEnumerable<IDomainEvent> domainEvents, CancellationToken cancellationToken = default);
}
