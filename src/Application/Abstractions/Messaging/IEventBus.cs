namespace MicroserviceStarter.Application.Abstractions.Messaging;

/// <summary>
/// Abstraction over the message bus so the application layer does not depend on
/// a specific transport (MassTransit, NServiceBus, Azure Service Bus, ...).
/// </summary>
public interface IEventBus
{
    Task PublishAsync<TMessage>(TMessage message, CancellationToken cancellationToken = default)
        where TMessage : class;
}
