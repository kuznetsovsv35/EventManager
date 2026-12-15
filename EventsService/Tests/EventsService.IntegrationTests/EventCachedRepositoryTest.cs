using Common.Caching;
using Common.Tests;
using EventsService.Application;
using EventsService.Application.DTO;
using EventsService.Caching.Configuration;
using EventsService.Caching.Services;
using EventsService.Database;
using EventsService.Database.Repositories;
using EventsService.Domain;
using Microsoft.Extensions.Options;
using Moq;

namespace EventsService.IntegrationTests;

[Collection(nameof(ContainersCollection))]
public class EventCachedRepositoryTest(ContainerWrapper testContainer) : DatabaseTestBase(testContainer)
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
            .Setup(x => x.GetAsync<Event>(It.IsAny<string>(), CancellationToken.None))
            .Returns(() => Task.FromResult<Event?>(null));
        mock
            .Setup(x => x.SetAsync<Event>(It.IsAny<string>(), It.IsAny<Event>(), TimeSpan.FromSeconds(_cacheOpts.EventTtlSeconds), CancellationToken.None))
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
    
    static IEventCachedRepository CreateRepository(EventsDbContext db)
        => new EventCachedRepository(new EventRepository(db), _cache, _options);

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