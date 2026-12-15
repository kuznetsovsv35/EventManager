using StackExchange.Redis;
using Moq;

namespace Common.Tests.Redis.Private;

class InMemoryDatabase : Mock<IDatabase>
{
    readonly IDictionary<RedisKey, RedisValue> _store;
    internal InMemoryDatabase(IDictionary<RedisKey, RedisValue> store)
    {
        _store = store;
    }    
}