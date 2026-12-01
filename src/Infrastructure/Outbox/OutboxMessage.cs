using System.Text.Json;

namespace MicroserviceStarter.Infrastructure.Outbox;

/// <summary>
/// A message staged in the transactional outbox. It is committed in the same
/// database transaction as the business change, then published by the background
/// <see cref="OutboxProcessorBackgroundService"/>.
/// </summary>
public sealed class OutboxMessage
{
    public Guid Id { get; set; }

    /// <summary>Fully qualified CLR type name of the serialized message.</summary>
    public string Type { get; set; } = string.Empty;

    /// <summary>JSON payload.</summary>
    public string Payload { get; set; } = string.Empty;

    public DateTime OccurredOnUtc { get; set; }

    public DateTime? ProcessedOnUtc { get; set; }

    public string? Error { get; set; }

    public static OutboxMessage Create<TMessage>(TMessage message, DateTime occurredOnUtc)
        where TMessage : class
    {
        return new OutboxMessage
        {
            Id = Guid.NewGuid(),
            Type = typeof(TMessage).AssemblyQualifiedName!,
            Payload = JsonSerializer.Serialize(message),
            OccurredOnUtc = occurredOnUtc,
        };
    }
}
