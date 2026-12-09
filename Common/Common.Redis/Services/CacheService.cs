using System.Text.Json;
using Common.Caching;
using Common.Redis.Configuration;
using Microsoft.Extensions.Options;
using StackExchange.Redis;

namespace Common.Redis.Services;

public class CacheService<TOptions>(
    IConnectionMultiplexer multiplexer, 
    IOptions<TOptions> options) : ICacheService where TOptions : RedisOptions
{
    readonly RedisOptions _options = options.Value;

    readonly IDatabase _db = multiplexer.GetDatabase();

    public async Task<T?> GetAsync<T>(string key, CancellationToken ct = default)
    {
        var value = await _db.StringGetAsync(key);
        return value.HasValue
            ? JsonSerializer.Deserialize<T>(value.ToString())
            : default;
    }

    public async Task SetAsync<T>(string key, T value, TimeSpan? ttl = null, CancellationToken ct = default)
    {
        var json = JsonSerializer.Serialize(value);
        await _db.StringSetAsync(key, json, ttl ?? TimeSpan.FromSeconds(_options.DefaultTtlSeconds));
    }

    public Task RemoveAsync(string key, CancellationToken ct = default)
        => _db.KeyDeleteAsync(key);
}
