using MicroserviceStarter.Application.Abstractions.Messaging;
using MicroserviceStarter.Infrastructure.Database;
using MicroserviceStarter.Infrastructure.Outbox;

namespace MicroserviceStarter.Infrastructure.Messaging;

/// <summary>
/// Stages integration events in the transactional outbox (same <see cref="ApplicationDbContext"/>
/// unit of work as the business change) instead of publishing immediately.
/// </summary>
internal sealed class OutboxEventBus(ApplicationDbContext context) : IEventBus
{
    public Task PublishAsync<TMessage>(TMessage message, CancellationToken cancellationToken = default)
        where TMessage : class
    {
        context.OutboxMessages.Add(OutboxMessage.Create(message, DateTime.UtcNow));

        return Task.CompletedTask;
    }
}
