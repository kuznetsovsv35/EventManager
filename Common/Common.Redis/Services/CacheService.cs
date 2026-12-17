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
        catch (Exception exception)
            when (HandleException(exception, $"Unable get value for key {key}"))
        { }

        return default;
    }

    public async Task SetAsync<T>(string key, T value, TimeSpan? ttl = null, CancellationToken ct = default)
    {
        try
        {
            var json = JsonSerializer.Serialize(value);
            await _db.Value.StringSetAsync(key, json, ttl ?? TimeSpan.FromSeconds(_options.DefaultTtlSeconds), false, When.Always, CommandFlags.None);
        }
        catch (Exception exception)
            when (HandleException(exception, $"Unable set/update value for key {key}"))
        { }
    }

    public async Task RemoveAsync(string key, CancellationToken ct = default)
    {
        try { await _db.Value.KeyDeleteAsync(key); }
        catch (Exception exception)
            when (HandleException(exception, $"Unable remove value for key {key}"))
        { }
    }

    bool HandleException(Exception ex, string operation)
    {
        string? message = ex switch
        {
            RedisException { Message: string s } => s,
            RedisTimeoutException { Message: string s } => s,
            _ => null
        };

        if (message is not null)
        {
            logger.LogError("{operation} ({message}).", operation, message);
            return true;
        }
        return false;
    }
}
