using Common.Caching;
using Common.Redis.Configuration;
using Common.Redis.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Common.Redis.DI;

public static class DependencyInjection
{
    public static IServiceCollection ConfigureRedis(this IServiceCollection services)
        => services
            .AddOptions<RedisOptions>()
            .BindConfiguration("Cache:Redis")
            .ValidateDataAnnotations()
            .ValidateOnStart().Services
            .AddSingleton<IRedisConnection, RedisConnection>()
            .AddSingleton<ICacheService, CacheService>();
}
