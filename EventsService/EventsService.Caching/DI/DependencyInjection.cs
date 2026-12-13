using Common.Redis.DI;
using EventsService.Application.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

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
        .Services
        
        .AddSingleton(p => p.GetRequiredService<IOptions<CacheOptions>>().Value);
}
