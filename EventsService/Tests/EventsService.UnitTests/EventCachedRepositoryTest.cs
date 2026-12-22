using Common.Caching;
using Common.Tests;
using EventsService.Application;
using EventsService.Application.DTO;
using EventsService.Caching;
using EventsService.Caching.Configuration;
using EventsService.Caching.Services;
using EventsService.Domain;
using Microsoft.Extensions.Options;
using Moq;

namespace EventsService.UnitTests;

public class EventCachedRepositoryTests
{
    readonly Mock<ICacheService> _cache = new();
    readonly Mock<IEventRepository> _inner = new();
    readonly Mock<IOptions<CacheOptions>> _opts = new();
    readonly IEventCachedRepository _sut;
    readonly CacheOptions _cacheOptions = new();

    public EventCachedRepositoryTests()
    {
        _opts
            .SetupGet(x => x.Value)
            .Returns(_cacheOptions);

        _sut = new EventCachedRepository(_inner.Object, _cache.Object, _opts.Object);
    }

    private static Event TestEvent()
    {
        var startAt = DateTime.UtcNow.AddMonths(1);
        var endAt = startAt.AddHours(2);
        return new(50)
        {
            Title = "Test Event",
            StartAt = DateTime.UtcNow.AddMonths(1),
            EndAt = endAt
        };
    }

    [Trait(Category.Name, Category.Cache)]
    [Fact]
    public async Task GetAsync_CacheHit_ReturnsFromCache_DoesNotCallDb()
    {
        // Arrange
        var cached = TestEvent().ToOutputData();
        var eventId = cached.Id;

        _cache
            .Setup(c => c.GetAsync<EventOutputData>(CacheKeys.EventKey(cached.Id), It.IsAny<CancellationToken>()))
            .ReturnsAsync(cached);

        // Act
        var result = await _sut.GetEventAsync(eventId, CancellationToken.None);

        // Assert
        Assert.Equal(cached, result);

        _inner.Verify(r => r.GetEventAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
        _cache.Verify(c => c.SetAsync(It.IsAny<string>(), It.IsAny<Event>(), It.IsAny<TimeSpan?>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Trait(Category.Name, Category.Cache)]
    [Fact]
    public async Task GetAsync_CacheMiss_FetchesFromDb_AndStoresInCache()
    {
        // Arrange
        var fromDb = TestEvent();
        var fromDbInfo = fromDb.ToOutputData();
        var existingId = fromDb.Id;
        var existingKey = CacheKeys.EventKey(existingId);
        var missId = Guid.NewGuid();
        var missKey = CacheKeys.EventKey(missId);

        _cache
            .Setup(c => c.GetAsync<EventOutputData?>(missKey, It.IsAny<CancellationToken>()))
            .ReturnsAsync((EventOutputData?)null);

        _inner
            .Setup(r => r.GetEventAsync(existingId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(fromDb);

        // Act
        var result = await _sut.GetEventAsync(existingId, CancellationToken.None);

        // Assert
        Assert.Equal(fromDbInfo, result);
        _inner.Verify(r => r.GetEventAsync(existingId, It.IsAny<CancellationToken>()), Times.Once);
        _cache.Verify(c => c.SetAsync(existingKey, fromDbInfo, It.IsAny<TimeSpan?>(), It.IsAny<CancellationToken>()), Times.Once);
    }


    [Trait(Category.Name, Category.Cache)]
    [Fact]
    public async Task CreateAsync_InvalidatesListCache_AndWritesToDb()
    {
        // Arrange
        var test = TestEvent();
        var info = test.ToOutputData();
        var key = CacheKeys.EventKey(test.Id);

        _inner
            .Setup(r => r.AddEventAsync(test, It.IsAny<CancellationToken>()))
            .ReturnsAsync(test);

        // Act
        await _sut.AddEventAsync(test, CancellationToken.None);

        // Assert
        _inner.Verify(r => r.AddEventAsync(test, It.IsAny<CancellationToken>()), Times.Once);
        _cache.Verify(c => c.SetAsync(key, info, It.IsAny<TimeSpan?>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Trait(Category.Name, Category.Cache)]
    [Fact]
    public async Task UpdateAsync_InvalidatesEntity()
    {
        // Arrange
        var test = TestEvent();
        var eventId = test.Id;
        var key = CacheKeys.EventKey(test.Id);

        _inner
            .Setup(r => r.UpdateEventAsync(eventId, It.IsAny<Action<Event>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(test);

        // Act
        await _sut.UpdateEventAsync(test.Id, e => { e.Title = "Updated"; }, CancellationToken.None);

        // Assert
        _inner.Verify(r => r.UpdateEventAsync(test.Id, It.IsAny<Action<Event>>(), It.IsAny<CancellationToken>()), Times.Once);
        _cache.Verify(c => c.RemoveAsync(key, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Trait(Category.Name, Category.Cache)]
    [Fact]
    public async Task DeleteAsync_InvalidatesEntity()
    {
        // Arrange
        var test = TestEvent();
        var eventId = test.Id;
        var key = CacheKeys.EventKey(eventId);

        _inner
            .Setup(r => r.DeleteEventAsync(eventId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(test);

        // Act
        await _sut.DeleteEventAsync(eventId, CancellationToken.None);

        // Assert
        _inner.Verify(r => r.DeleteEventAsync(eventId, It.IsAny<CancellationToken>()), Times.Once);
        _cache.Verify(c => c.RemoveAsync(key, It.IsAny<CancellationToken>()), Times.Once);
    }
}
