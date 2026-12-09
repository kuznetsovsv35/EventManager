using Common.Caching;
using Common.Redis.Configuration;
using Common.Redis.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using StackExchange.Redis;

namespace Common.Redis.DI;

public static class DependencyInjection
{
    public static IServiceCollection ConfigureRedis<TOptions>(
        this IServiceCollection services, 
        IConfiguration config, 
        string sectionPath) where TOptions : RedisOptions
    {
        services.AddOptions<TOptions>().BindConfiguration(sectionPath);

        services.AddSingleton<IConnectionMultiplexer>(provider =>
        {
            string connectionString = provider.GetRequiredService<IOptions<TOptions>>().Value.ConnectionString;
            return ConnectionMultiplexer.Connect(connectionString);
        });

        services.AddSingleton<ICacheService, CacheService<TOptions>>();
        return services;
    }
}
