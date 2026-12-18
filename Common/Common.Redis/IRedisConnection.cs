using StackExchange.Redis;

namespace Common.Redis;

public interface IRedisConnection
{
    IDatabase GetDatabase();
}
