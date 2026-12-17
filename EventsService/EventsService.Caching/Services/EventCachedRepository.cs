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
    static string EventKey(Guid id) => $"event:{id}";
    static readonly string TopEventKey = "events:top";

    async Task<EventOutputData> IEventCachedRepository.AddEventAsync(Event @event, CancellationToken cancellation)
    {
        var addedEvent = (await repository.AddEventAsync(@event, cancellation)).ToOutputData();
        await UpdateEventCache(addedEvent, cancellation);
        return addedEvent;
    }

    async Task<EventOutputData?> IEventCachedRepository.DeleteEventAsync(Guid id, CancellationToken cancellation)
    {
        if ((await repository.DeleteEventAsync(id, cancellation))?.ToOutputData() is EventOutputData deletedEvent)
        {
            await DeleteEventCache(deletedEvent, cancellation);
            return deletedEvent;
        }
        return null;
    }

    async Task<EventOutputData?> IEventCachedRepository.ExecuteEventBookingAsync(Guid bookingId, Guid eventId, Guid userId, Func<EventBooking, bool> action, CancellationToken cancellation)
    {
        if ((await repository.ExecuteEventBookingAsync(bookingId, eventId, userId, action, cancellation))?.ToOutputData() is EventOutputData updatedEvent)
        {
            await DeleteEventCache(updatedEvent, cancellation);
            return updatedEvent;
        }

        return null;
    }

    async Task<EventOutputData?> IEventCachedRepository.GetEventAsync(Guid id, CancellationToken cancellation)
    {
        if (await cache.GetAsync<EventOutputData>(EventKey(id), cancellation) is EventOutputData cachedEvent)
            return cachedEvent;

        if ((await repository.GetEventAsync(id, cancellation))?.ToOutputData() is EventOutputData foundEvent)
        {
            await UpdateEventCache(foundEvent, cancellation);
            return foundEvent;
        }

        return null;
    }

    public IQueryable<Event> GetEvents(Expression<Func<Event, bool>>? filter = null)
        => repository.GetEvents(filter);

    async IAsyncEnumerable<EventOutputData> IEventCachedRepository.GetTopEventsByFillRate(int count, [EnumeratorCancellation] CancellationToken cancellation)
    {
        var cached = await cache.GetAsync<List<EventOutputData>>(TopEventKey, cancellation).ConfigureAwait(false);

        if (cached != null)
        {
            foreach (var item in cached) yield return item;
            yield break;
        }

        IAsyncEnumerable<Event> top = repository.GetTopEventsByFillRate(count, cancellation);
        List<EventOutputData> list = await top.Select(e => e.ToOutputData()).ToListAsync(cancellation).ConfigureAwait(false);
        await cache.SetAsync(TopEventKey, list, TimeSpan.FromSeconds(_option.TopEventsTtlSeconds), cancellation).ConfigureAwait(false);

        foreach (var item in list) yield return item;
    }

    async Task<EventOutputData?> IEventCachedRepository.UpdateEventAsync(Guid id, Action<Event> update, CancellationToken cancellation)
    {
        if ((await repository.UpdateEventAsync(id, update, cancellation))?.ToOutputData() is EventOutputData updatedEvent)
        {
            await DeleteEventCache(updatedEvent, cancellation);
            return updatedEvent;
        }

        return null;
    }

    Task UpdateEventCache(EventOutputData cached, CancellationToken cancellation)
        => cache.SetAsync(EventKey(cached.Id), cached, TimeSpan.FromSeconds(_option.EventTtlSeconds), cancellation);

    Task DeleteEventCache(EventOutputData cached, CancellationToken cancellation)
        => cache.RemoveAsync(EventKey(cached.Id), cancellation);

}
