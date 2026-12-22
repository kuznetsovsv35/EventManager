using Authorization;
using Common.Caching;
using Common.Contracts.Kafka;
using Common.Data;
using Common.Infrastructure.Services;
using Common.Kafka;
using Common.Services;
using Common.Synchronization;
using EventsService.Application;
using EventsService.Application.DTO;
using EventsService.Application.Services;
using EventsService.Caching.Configuration;
using EventsService.Caching.Services;
using EventsService.Database.Repositories;
using EventsService.Domain;
using EventsService.Kafka.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;

namespace EventsService.UnitTests;

/// <summary>
/// Контекст методов теста.
/// </summary>
public class TestContext
{
    static CacheOptions _cacheOpts = new()
    {
        EventTtlSeconds = 5,
        TopEventsTtlSeconds = 30
    };

    static ICacheService CreateCacheService()
    {
        Mock<ICacheService> mock = new();
        mock
            .Setup(x => x.GetAsync<EventOutputData>(It.IsAny<string>(), CancellationToken.None))
            .Returns(() => Task.FromResult<EventOutputData?>(null));
        mock
            .Setup(x => x.SetAsync(It.IsAny<string>(), It.IsAny<EventOutputData>(), TimeSpan.FromSeconds(_cacheOpts.EventTtlSeconds), CancellationToken.None))
            .Returns(() => Task.CompletedTask);
        mock
            .Setup(x => x.RemoveAsync(It.IsAny<string>(), CancellationToken.None))
            .Returns(() => Task.CompletedTask);

        return mock.Object;
    }

    static ICacheService _cache = CreateCacheService();

    static IOptions<CacheOptions> CreateOptions()
    {
        Mock<IOptions<CacheOptions>> mock = new();
        mock.SetupGet(x => x.Value).Returns(_cacheOpts);
        return mock.Object;
    }
    static IOptions<CacheOptions> _options = CreateOptions();

    readonly IServiceCollection _services;

    public TestContext()
    {
        var currentUser = new Mock<ICurrentUser>();

        _services = new ServiceCollection()
            .AddSingleton(_ => new TestDbContext($"Test_{Guid.NewGuid()}"))
            .AddScoped(provider => provider.GetRequiredService<TestDbContext>().CreateNewInstance())
            .AddScoped<IEventRepository, EventRepository>()
            .AddScoped<IFilter<Event>, FilterService<Event>>()
            .AddScoped<IPaginator<Event>, PaginateService<Event>>()
            .AddScoped<IEventService, EventService>()
            .AddSingleton(_ => LoggerFactory.Create(builder => builder.AddConsole()).CreateLogger<TestContext>())
            .AddSingleton(_ => LoggerFactory.Create(builder => builder.AddConsole()).CreateLogger<BookingActionSubscriber>())
            .AddSingleton(provider =>
            {
                var mock = new Mock<IServiceScopeFactory>();
                mock.Setup(x => x.CreateScope()).Returns(provider.CreateScope());
                return mock.Object;
            })
            .AddSingleton<ISyncContextFactory, SyncContextFactory>()
            .AddScoped(provider =>
            {
                var mock = new Mock<IAppAuthorizationService>();
                mock.SetupGet(x => x.CurrentUser).Returns(currentUser.Object);
                return mock.Object;
            })
            .AddSingleton<IEventSubscriber<BookingActionMessage>, BookingActionSubscriber>()
            .AddSingleton(_ => _cache)
            .AddScoped<IEventCachedRepository, EventCachedRepository>()
            .AddSingleton(_ => _options);
    }

    public IServiceProvider CreateServiceProvider() => _services.BuildServiceProvider();
}
