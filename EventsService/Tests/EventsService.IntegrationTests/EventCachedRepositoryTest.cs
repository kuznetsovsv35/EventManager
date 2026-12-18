using Common.Caching;
using Common.Redis.Configuration;
using Common.Redis.Services;
using Common.Tests;
using Common.Tests.Redis.Services;
using EventsService.Application;
using EventsService.Application.DTO;
using EventsService.Caching;
using EventsService.Caching.Configuration;
using EventsService.Caching.Services;
using EventsService.Database;
using EventsService.Database.Repositories;
using EventsService.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;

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

    static ICacheService CreateCache() => new CacheService(
        CreateOptions(() => new RedisOptions
        {
            ConnectionString = string.Empty,
            ConnectTimeoutMilliseconds = 1000,
            ConnectRetry = 1,
            DefaultTtlSeconds = 5
        }),
        new InMemoryRedisConnection(),
        new Mock<ILogger<CacheService>>().Object);

    static IEventCachedRepository CreateRepository(EventsDbContext db, ICacheService cache)
        => new EventCachedRepository(
            new EventRepository(db),
            cache,
            CreateOptions(() => new CacheOptions()
            {
                EventTtlSeconds = 300,
                TopEventsTtlSeconds = 60
            }));

    [Trait(Category.Name, Category.Cache)]
    [Fact]
    public async Task AddNewEvent_Success()
    {
        // Given
        await ResetDatabase();
        var cache = CreateCache();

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
        IEventCachedRepository workRepository = CreateRepository(workContext, cache);
        await workRepository.AddEventAsync(@event, CancellationToken.None);

        // Then
        await using var verifyContext = CreateDbContext();
        IEventCachedRepository verifyRepository = CreateRepository(verifyContext, cache);
        var eventAdded = await verifyRepository.GetEventAsync(@event.Id, CancellationToken.None);
        var eventCached = await cache.GetAsync<EventOutputData>(CacheKeys.EventKey(@event.Id));

        Assert.NotNull(eventAdded);
        Assert.Equal(info, eventAdded);
        Assert.Equal(info, eventCached);
    }

    [Trait(Category.Name, Category.Cache)]
    [Fact]
    public async Task UpdateEvent_Success()
    {
        // Given
        await ResetDatabase();
        var cache = CreateCache();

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
        IEventCachedRepository workRepository = CreateRepository(workContext, cache);

        EventOutputData? modified = await workRepository.UpdateEventAsync(@event.Id, e =>
        {
            e.Title = "New Title";
            e.Description = "New Description";
            e.StartAt = @event.StartAt.AddHours(2);
            e.EndAt = @event.EndAt.AddHours(2);
        }, CancellationToken.None);

        // Then
        var cached = await cache.GetAsync<EventOutputData>(CacheKeys.EventKey(@event.Id), CancellationToken.None);

        await using var verifyContext = CreateDbContext();
        IEventCachedRepository verifyRepository = CreateRepository(verifyContext, cache);
        var updated = await verifyRepository.GetEventAsync(@event.Id, CancellationToken.None);

        Assert.NotNull(updated);
        Assert.Equal(modified, updated);
        Assert.Null(cached);
    }

    [Trait(Category.Name, Category.Cache)]
    [Fact]
    public async Task DeleteEvent_Success()
    {
        // Given
        await ResetDatabase();
        var cache = CreateCache();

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
        IEventCachedRepository workRepository = CreateRepository(workContext, cache);
        var deleting = await workRepository.GetEventAsync(@event.Id, CancellationToken.None)!;
        var deleted = await workRepository.DeleteEventAsync(@event.Id, CancellationToken.None);

        // Then
        await using var verifyContext = CreateDbContext();
        IEventCachedRepository verifyRepository = CreateRepository(verifyContext, cache);
        var found = await verifyRepository.GetEventAsync(@event.Id, CancellationToken.None);
        var cached = await cache.GetAsync<EventOutputData>(CacheKeys.EventKey(@event.Id));

        Assert.Null(found);
        Assert.Equal(info, deleting);
        Assert.Null(cached);
    }

    [Trait(Category.Name, Category.Cache)]
    [Fact]
    public async Task Top10_Test()
    {
        // Given
        await ResetDatabase();
        var cache = CreateCache();

        const int eventCount = 20;
        const int topCount = 10;
        const int seats = 50;
        DateTime startAt = DateTime.UtcNow.AddMonths(1);
        DateTime endAt = startAt.AddHours(2);

        List<Event> events = Enumerable
            .Range(1, eventCount)
            .Select(number =>
            {
                var e = new Event(seats)
                {
                    Title = $"Event {number}",
                    StartAt = startAt,
                    EndAt = endAt
                };

                e.TryReserveSeats(Random.Shared.Next(1, seats));
                return e;
            })
            .ToList();

        {
            await using var context = CreateDbContext();
            await context.Events.AddRangeAsync(events);
            await context.SaveChangesAsync();
        }

        async Task<List<EventOutputData>> GetExpected()
        {
            await using var context = CreateDbContext();
            return await context.Events
                .AsNoTracking()
                .OrderByDescending(e => e.FillRate)
                .Take(topCount)
                .Select(e => e.ToOutputData())
                .ToListAsync();
        }

        var expected = await GetExpected();

        // When
        async Task<List<EventOutputData>> GetActual()
        {
            await using var context = CreateDbContext();
            IEventCachedRepository repository = CreateRepository(context, cache);
            return await repository
                .GetTopEventsByFillRate(topCount, CancellationToken.None)
                .ToListAsync();
        }

        var actual = await GetActual();

        var cached = await cache.GetAsync<List<EventOutputData>>(CacheKeys.TopEventsKey(topCount));

        // Then
        Assert.Equal(expected, actual);

        var checkSorted = (IList<EventOutputData> list)
            =>
        {
            for (int i = 0; i < list.Count - 1; i++)
                Assert.True(list[i].FillRate >= list[i + 1].FillRate);
        };

        checkSorted(expected);
        checkSorted(actual);
        Assert.Equal(actual, cached);
    }
}