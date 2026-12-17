using Common.Redis;
using Moq;
using StackExchange.Redis;
using System.Collections.Concurrent;

namespace Common.Tests.Redis.Services;

public class InMemoryRedisConnection : IRedisConnection
{
    private readonly ConcurrentDictionary<RedisKey, RedisItem> _store = new();

    public IDatabase GetDatabase()
    {
        var mockDb = new Mock<IDatabase>();

        mockDb
            .Setup(d => d.StringGetAsync(It.IsAny<RedisKey>(), It.IsAny<CommandFlags>()))
            .ReturnsAsync((RedisKey key, CommandFlags _) =>
            {
                if (_store.TryGetValue(key, out var item))
                    if ((DateTime.UtcNow - item.CachedAt) <= item.Ttl)
                        return item.Value;

                return RedisValue.Null;
            });

        mockDb
            .Setup(d => d.StringSetAsync(
                It.IsAny<RedisKey>(),
                It.IsAny<RedisValue>(),
                It.IsAny<TimeSpan?>(),
                It.IsAny<bool>(),
                It.IsAny<When>(),
                It.IsAny<CommandFlags>()))            
            .ReturnsAsync((RedisKey key, RedisValue value, TimeSpan? ttl, bool _, When _, CommandFlags _) =>
            {
                _store[key] = new RedisItem(value, DateTime.UtcNow, ttl ?? TimeSpan.FromSeconds(1));
                return true;
            });

        mockDb
            .Setup(d => d.KeyDeleteAsync(
                It.IsAny<RedisKey>(),
                It.IsAny<CommandFlags>()))
            .ReturnsAsync((RedisKey key, CommandFlags _) => _store.Remove(key, out var _));

        return mockDb.Object;
    }

    record RedisItem(RedisValue Value, DateTime CachedAt, TimeSpan Ttl);
}
