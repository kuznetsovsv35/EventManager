using Common.Redis;
using Common.Tests.Redis.Private;
using StackExchange.Redis;
using System.Collections.Concurrent;

namespace Common.Tests.Redis.Services;

public class InMemoryRedisConnection : IRedisConnection
{
    private readonly ConcurrentDictionary<RedisKey, RedisValue> _store = new();

    public IDatabase GetDatabase() => new InMemoryDatabase(_store).Object;
}
