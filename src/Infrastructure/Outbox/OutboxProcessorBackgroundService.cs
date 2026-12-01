using System.Text.Json;
using MassTransit;
using MicroserviceStarter.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace MicroserviceStarter.Infrastructure.Outbox;

/// <summary>
/// Publishes unprocessed outbox messages and marks them processed. Combined with
/// <see cref="OutboxMessage"/> staging in the unit of work, this guarantees
/// at-least-once delivery of integration events.
/// </summary>
internal sealed class OutboxProcessorBackgroundService(
    IServiceScopeFactory scopeFactory,
    ILogger<OutboxProcessorBackgroundService> logger) : BackgroundService
{
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(2);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessOnceAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Unhandled error while processing the outbox.");
            }

            await Task.Delay(PollInterval, stoppingToken);
        }
    }

    private async Task ProcessOnceAsync(CancellationToken cancellationToken)
    {
        using IServiceScope scope = scopeFactory.CreateScope();
        ApplicationDbContext db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        IPublishEndpoint publishEndpoint = scope.ServiceProvider.GetRequiredService<IPublishEndpoint>();

        List<OutboxMessage> messages = await db.OutboxMessages
            .Where(m => m.ProcessedOnUtc == null)
            .OrderBy(m => m.OccurredOnUtc)
            .Take(100)
            .ToListAsync(cancellationToken);

        foreach (OutboxMessage message in messages)
        {
            Type? messageType = Type.GetType(message.Type);

            if (messageType is null)
            {
                logger.LogWarning("Skipping outbox message {Id} with unknown type {Type}.", message.Id, message.Type);
                continue;
            }

            object? payload = JsonSerializer.Deserialize(message.Payload, messageType);

            if (payload is null)
            {
                logger.LogWarning("Skipping outbox message {Id}: empty payload.", message.Id);
                continue;
            }

            await publishEndpoint.Publish(payload, messageType, cancellationToken);

            message.ProcessedOnUtc = DateTime.UtcNow;
        }

        await db.SaveChangesAsync(cancellationToken);
    }
}
