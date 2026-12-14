using System.Linq.Expressions;
using Common.Caching;
using EventsService.Application;
using EventsService.Application.Configuration;
using EventsService.Domain;
using Microsoft.Extensions.Options;

namespace EventsService.Caching.Services;

public class EventCachedRepository(
    IEventRepository repository,
    ICacheService cache,
    IOptions<CacheOptions> options
) : IEventCachedRepository
{
    readonly CacheOptions _option = options.Value;

    static string EventKey(Guid id) => $"event:{id}";
    static readonly string TopEventKey = "events:top";
    
    public async Task<Event> AddEventAsync(Event @event, CancellationToken cancellation)
    {
        var addedEvent = await repository.AddEventAsync(@event, cancellation);
        await cache.SetAsync(EventKey(addedEvent.Id), addedEvent, TimeSpan.FromSeconds(_option.EventTtlSeconds));
        return addedEvent;
    }

    public async Task<Event?> DeleteEventAsync(Guid id, CancellationToken cancellation)
    {
        if (await repository.DeleteEventAsync(id, cancellation) is Event deletedEvent)
        {
            await cache.RemoveAsync(EventKey(deletedEvent.Id), cancellation);
            return deletedEvent;
        }
        return null;
    }

    public Task ExecuteEventBookingAsync(Guid bookingId, Guid eventId, Guid userId, Func<EventBooking, bool> action, CancellationToken cancellation)
        => repository.ExecuteEventBookingAsync(bookingId, eventId, userId, action, cancellation);

    public async Task<Event?> GetEventAsync(Guid id, CancellationToken cancellation)
    {
        if (await cache.GetAsync<Event>(EventKey(id), cancellation) is Event cachedEvent)
            return cachedEvent;
        
        if (await repository.GetEventAsync(id, cancellation) is Event foundEvent)
        {
            await cache.SetAsync(EventKey(foundEvent.Id), foundEvent, TimeSpan.FromSeconds(_option.EventTtlSeconds), cancellation);
            return foundEvent;
        }

        return null;
    }

    public IQueryable<Event> GetEvents(Expression<Func<Event, bool>>? filter = null)
        => repository.GetEvents(filter);

    public IAsyncEnumerable<Event> GetTopEventsByFillRate(int count)
    {
        if (cache.GetAsync<List<Event>>(TopEventKey) is IEnumerable<Event> top)
            return top.ToAsyncEnumerable();

        List<Event> list = new(count);
        await foreach (var e in  repository.GetTopEventsByFillRate(count);
    }

    public Task<Event?> UpdateEventAsync(Guid id, Action<Event> update, CancellationToken cancellation)
        => UpdateEventAsync(id, update, cancellation);
}
