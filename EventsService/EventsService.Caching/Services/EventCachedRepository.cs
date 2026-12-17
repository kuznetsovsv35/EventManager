using System.Linq.Expressions;
using System.Runtime.CompilerServices;
using Common.Caching;
using EventsService.Application;
using EventsService.Application.DTO;
using EventsService.Caching.Configuration;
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
    async Task<EventOutputData> IEventCachedRepository.AddEventAsync(Event @event, CancellationToken cancellation)
    {
        var addedEvent = (await repository.AddEventAsync(@event, cancellation)).ToOutputData();
        await UpdateEventCache(CacheKeys.EventKey(addedEvent.Id), addedEvent, cancellation);
        return addedEvent;
    }

    async Task<EventOutputData?> IEventCachedRepository.DeleteEventAsync(Guid id, CancellationToken cancellation)
    {
        if ((await repository.DeleteEventAsync(id, cancellation))?.ToOutputData() is EventOutputData deletedEvent)
        {
            await DeleteEventCache(CacheKeys.EventKey(id), deletedEvent, cancellation);
            return deletedEvent;
        }
        return null;
    }

    async Task<EventOutputData?> IEventCachedRepository.ExecuteEventBookingAsync(Guid bookingId, Guid eventId, Guid userId, Func<EventBooking, bool> action, CancellationToken cancellation)
    {
        if ((await repository.ExecuteEventBookingAsync(bookingId, eventId, userId, action, cancellation))?.ToOutputData() is EventOutputData updatedEvent)
        {
            await DeleteEventCache(CacheKeys.EventKey(updatedEvent.Id), updatedEvent, cancellation);
            return updatedEvent;
        }

        return null;
    }

    async Task<EventOutputData?> IEventCachedRepository.GetEventAsync(Guid id, CancellationToken cancellation)
    {
        string key = CacheKeys.EventKey(id);
        
        if (await cache.GetAsync<EventOutputData>(key, cancellation) is EventOutputData cachedEvent)
            return cachedEvent;

        if ((await repository.GetEventAsync(id, cancellation))?.ToOutputData() is EventOutputData foundEvent)
        {
            await UpdateEventCache(key, foundEvent, cancellation);
            return foundEvent;
        }

        return null;
    }

    public IQueryable<Event> GetEvents(Expression<Func<Event, bool>>? filter = null)
        => repository.GetEvents(filter);

    async IAsyncEnumerable<EventOutputData> IEventCachedRepository.GetTopEventsByFillRate(int count, [EnumeratorCancellation] CancellationToken cancellation)
    {
        var key = CacheKeys.TopEventsKey(count);
        var cached = await cache.GetAsync<List<EventOutputData>>(key, cancellation).ConfigureAwait(false);

        if (cached != null)
        {
            foreach (var item in cached) yield return item;
            yield break;
        }

        IAsyncEnumerable<Event> top = repository.GetTopEventsByFillRate(count, cancellation);
        List<EventOutputData> list = await top.Select(e => e.ToOutputData()).ToListAsync(cancellation).ConfigureAwait(false);
        await cache.SetAsync(key, list, TimeSpan.FromSeconds(_option.TopEventsTtlSeconds), cancellation).ConfigureAwait(false);

        foreach (var item in list) yield return item;
    }

    async Task<EventOutputData?> IEventCachedRepository.UpdateEventAsync(Guid id, Action<Event> update, CancellationToken cancellation)
    {
        if ((await repository.UpdateEventAsync(id, update, cancellation))?.ToOutputData() is EventOutputData updatedEvent)
        {
            await DeleteEventCache(CacheKeys.EventKey(updatedEvent.Id), updatedEvent, cancellation);
            return updatedEvent;
        }

        return null;
    }

    Task UpdateEventCache(string key,  EventOutputData cached, CancellationToken cancellation)
        => cache.SetAsync(key, cached, TimeSpan.FromSeconds(_option.EventTtlSeconds), cancellation);

    Task DeleteEventCache(string key, EventOutputData cached, CancellationToken cancellation)
        => cache.RemoveAsync(key, cancellation);

}
