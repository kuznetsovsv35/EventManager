using Common.Redis.Configuration;
using Microsoft.Extensions.Options;
using StackExchange.Redis;

namespace Common.Redis.Services;

public class RedisConnection(IOptions<RedisOptions> options) : IRedisConnection
{
    readonly Lazy<IConnectionMultiplexer> _multiplexer = new(() =>
    {
        var opts = options.Value;
        var config = ConfigurationOptions.Parse(opts.ConnectionString);
        config.AbortOnConnectFail = false;
        config.ConnectTimeout = opts.ConnectTimeoutMilliseconds;
        config.ConnectRetry = opts.ConnectRetry;
        return ConnectionMultiplexer.Connect(config);
    }, LazyThreadSafetyMode.ExecutionAndPublication);

    public IDatabase GetDatabase() => _multiplexer.Value.GetDatabase();
}
