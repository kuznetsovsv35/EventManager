using System.Text.Json;
using Common.Caching;
using Common.Redis.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using StackExchange.Redis;

namespace Common.Redis.Services;

public class CacheService(
    IConnectionMultiplexer multiplexer, 
    IOptions<RedisOptions> options,
    ILogger<CacheService> logger
) : ICacheService
{
    readonly RedisOptions _options = options.Value;

    readonly IDatabase _db = multiplexer.GetDatabase();

    public async Task<T?> GetAsync<T>(string key, CancellationToken ct = default)
    {
        try
        {
            var value = await _db.StringGetAsync(key);
            return value.HasValue
                ? JsonSerializer.Deserialize<T>(value.ToString())
                : default;
        }
        catch (RedisException exception)
        {
            logger.LogError(exception, "Unable gether value for key {key}.", key);
        }
        return default;
    }

    public async Task SetAsync<T>(string key, T value, TimeSpan? ttl = null, CancellationToken ct = default)
    {
        try
        {
            var json = JsonSerializer.Serialize(value);
            await _db.StringSetAsync(key, json, ttl ?? TimeSpan.FromSeconds(_options.DefaultTtlSeconds));
        }
        catch (RedisException exception)
        {
            logger.LogError(exception, "Unable set/update value for key {key}.", key);
        }
    }

    public async Task RemoveAsync(string key, CancellationToken ct = default)
    {
        try
        {
            await _db.KeyDeleteAsync(key);
        }
        catch (RedisException exception)
        {
            logger.LogError(exception, "Unable remove value for key {key}.", key);
        }
    }
}
