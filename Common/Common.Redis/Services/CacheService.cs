using System.Text.Json;
using Common.Caching;
using Common.Redis.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using StackExchange.Redis;

namespace Common.Redis.Services;

public class CacheService(
    IOptions<RedisOptions> options,
    IRedisConnection redis,
    ILogger<CacheService> logger
) : ICacheService
{
    readonly RedisOptions _options = options.Value;

    readonly Lazy<IDatabase> _db = new(() => redis.GetDatabase());

    public async Task<T?> GetAsync<T>(string key, CancellationToken ct = default)
    {
        try
        {
            var value = await _db.Value.StringGetAsync(key);
            return value.HasValue
                ? JsonSerializer.Deserialize<T>(value.ToString())
                : default;
        }
        catch (RedisException exception)
        {
            logger.LogError("Unable get value for key {key} ({message}).", key, exception.Message);
        }
        return default;
    }

    public async Task SetAsync<T>(string key, T value, TimeSpan? ttl = null, CancellationToken ct = default)
    {
        try
        {
            var json = JsonSerializer.Serialize(value);
            await _db.Value.StringSetAsync(key, json, ttl ?? TimeSpan.FromSeconds(_options.DefaultTtlSeconds), false, When.Always, CommandFlags.None);
        }
        catch (RedisException exception)
        {
            logger.LogError("Unable set/update value for key {key} ({message}).", key, exception.Message);
        }
    }

    public async Task RemoveAsync(string key, CancellationToken ct = default)
    {
        try
        {
            await _db.Value.KeyDeleteAsync(key);
        }
        catch (RedisException exception)
        {
            logger.LogError("Unable remove value for key {key} ({message}).", key, exception.Message);
        }
    }
}
