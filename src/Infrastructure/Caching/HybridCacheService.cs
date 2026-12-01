using MicroserviceStarter.Application.Abstractions.Caching;
using Microsoft.Extensions.Caching.Hybrid;

namespace MicroserviceStarter.Infrastructure.Caching;

/// <summary>
/// Caching backed by <see cref="HybridCache"/> (in-memory L1 + distributed L2 when
/// an <c>IDistributedCache</c> such as Redis is registered).
/// </summary>
internal sealed class HybridCacheService(HybridCache cache) : ICacheService
{
    public async Task<T?> GetOrCreateAsync<T>(
        string key,
        Func<CancellationToken, ValueTask<T>> factory,
        TimeSpan? expiration = null,
        CancellationToken cancellationToken = default)
    {
        var options = new HybridCacheEntryOptions
        {
            Expiration = expiration ?? TimeSpan.FromMinutes(5)
        };

        try
        {
            return await cache.GetOrCreateAsync(key, factory, options, cancellationToken: cancellationToken);
        }
        catch (InvalidOperationException)
        {
            // HybridCache does not cache null values; the factory returned null.
            return default;
        }
    }

    public async Task RemoveAsync(string key, CancellationToken cancellationToken = default) =>
        await cache.RemoveAsync(key, cancellationToken);
}
