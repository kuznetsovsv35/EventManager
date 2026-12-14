using Common.Redis.DI;
using EventsService.Caching.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace EventsService.Caching.DI;

public static class DependencyInjection
{
    public static IServiceCollection ConfigureCache(this IServiceCollection services)        
        => services
        .ConfigureRedis()
        .AddOptions<CacheOptions>()
        .BindConfiguration("Cache:EventsService")
        .ValidateDataAnnotations()
        .ValidateOnStart()
        .Services;
}
