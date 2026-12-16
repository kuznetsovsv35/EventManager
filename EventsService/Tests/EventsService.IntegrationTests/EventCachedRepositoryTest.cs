using Common.Caching;
using Common.Redis.Configuration;
using Common.Redis.Services;
using Common.Tests;
using Common.Tests.Redis.Services;
using EventsService.Application;
using EventsService.Application.DTO;
using EventsService.Caching.Configuration;
using EventsService.Caching.Services;
using EventsService.Database;
using EventsService.Database.Repositories;
using EventsService.Domain;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using StackExchange.Redis;

namespace EventsService.IntegrationTests;

[Collection(nameof(ContainersCollection))]
public class EventCachedRepositoryTest(ContainerWrapper testContainer) : DatabaseTestBase(testContainer)
{
    static IOptions<TOptions> CreateOptions<TOptions>(Func<TOptions> optionsFactory) where TOptions : class
    {
        Mock<IOptions<TOptions>> mock = new();
        mock.SetupGet(x => x.Value).Returns(optionsFactory);
        return mock.Object;
    }
    
    static ICacheService _cache = new CacheService(
        CreateOptions(() => new RedisOptions{
            ConnectionString = string.Empty,
            ConnectTimeoutMilliseconds = 1,
            ConnectRetry = 1,
            DefaultTtlSeconds = 1}),
            new InMemoryRedisConnection(),
            new Mock<ILogger<CacheService>>().Object);
  
    static IEventCachedRepository CreateRepository(EventsDbContext db)
        => new EventCachedRepository(
            new EventRepository(db), 
            _cache, 
            CreateOptions(() => new CacheOptions() {
                EventTtlSeconds = 5,
                TopEventsTtlSeconds = 30}));

    [Trait(Category.Name, Category.Cache)]
    [Fact]
    public async Task AddNewEvent_Success()
    {
        // Given
        await ResetDatabase();

        Event @event = new(10)
        {
            Title = "Event",
            Description = "Description",
            StartAt = DateTime.UtcNow,
            EndAt = DateTime.UtcNow.AddHours(1)
        };
        var info = @event.ToOutputData();

        // When
        await using var workContext = CreateDbContext();
        IEventCachedRepository workRepository = CreateRepository(workContext);
        await workRepository.AddEventAsync(@event, CancellationToken.None);

        // Then
        await using var verifyContext = CreateDbContext();
        IEventCachedRepository verifyRepository = CreateRepository(verifyContext);
        var eventAdded = await verifyRepository.GetEventAsync(@event.Id, CancellationToken.None);

        Assert.NotNull(eventAdded);
        Assert.Equal(info, eventAdded.ToOutputData());
    }

    [Trait(Category.Name, Category.Cache)]
    [Fact]
    public async Task UpdateEvent_Success()
    {
        // Given
        await ResetDatabase();

        Event @event = new(10)
        {
            Title = "Event",
            Description = "Description",
            StartAt = DateTime.UtcNow,
            EndAt = DateTime.UtcNow.AddHours(1)
        };

        await using var context = CreateDbContext();
        context.Events.Add(@event);
        await context.SaveChangesAsync();

        // When
        await using var workContext = CreateDbContext();
        IEventCachedRepository workRepository = CreateRepository(workContext);
        
        Event? modified = await workRepository.UpdateEventAsync(@event.Id, e =>
        {
            e.Title = "New Title";
            e.Description = "New Description";
            e.StartAt = @event.StartAt.AddHours(2);
            e.EndAt = @event.EndAt.AddHours(2);
        }, CancellationToken.None);
        
        var infoModified = modified?.ToOutputData();

        // Then
        await using var verifyContext = CreateDbContext();
        IEventCachedRepository verifyRepository = CreateRepository(verifyContext);
        var updated = await verifyRepository.GetEventAsync(@event.Id, CancellationToken.None);
        var infoUpdated = updated?.ToOutputData();

        Assert.NotNull(infoUpdated);
        Assert.Equal(infoModified, infoUpdated);
    }

    [Trait(Category.Name, Category.Cache)]
    [Fact]
    public async Task DeleteEvent_Success()
    {
        // Given
        await ResetDatabase();

        Event @event = new(10)
        {
            Title = "Event",
            Description = "Description",
            StartAt = DateTime.UtcNow,
            EndAt = DateTime.UtcNow.AddHours(1)
        };

        await using var context = CreateDbContext();
        context.Events.Add(@event);
        await context.SaveChangesAsync();
        var info = @event.ToOutputData();

        // When
        await using var workContext = CreateDbContext();
        IEventCachedRepository workRepository = CreateRepository(workContext);
        var deleting = await workRepository.GetEventAsync(@event.Id, CancellationToken.None)!;
        var deleted = await workRepository.DeleteEventAsync(@event.Id, CancellationToken.None);

        // Then
        await using var verifyContext = CreateDbContext();
        IEventCachedRepository verifyRepository = CreateRepository(verifyContext);
        var found = await verifyRepository.GetEventAsync(@event.Id, CancellationToken.None);

        Assert.Null(found);
        Assert.Equal(info, deleting?.ToOutputData());
    }
}