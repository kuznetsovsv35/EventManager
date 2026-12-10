using System.Linq.Expressions;
using EventsService.Application;
using EventsService.Domain;
using Microsoft.EntityFrameworkCore;

namespace EventsService.Database.Repositories;

public class EventRepository(EventsDbContext dbContext) : IEventRepository
{
    IQueryable<Event> IEventRepository.GetEvents(Expression<Func<Event, bool>>? filter)
    {
        if (filter is null)
            return dbContext.Events.AsNoTracking().OrderByDescending(e => e.StartAt);

        return dbContext.Events.AsNoTracking().Where(filter).OrderByDescending(e => e.StartAt);
    }

    Task<Event?> IEventRepository.GetEventAsync(Guid id, CancellationToken cancellation) 
        => _getEventById.Invoke(dbContext, id, cancellation);

    async Task<Event> IEventRepository.AddEventAsync(Event @event, CancellationToken cancellation)
    {
        dbContext.Events.Add(@event);
        await dbContext.SaveChangesAsync(cancellation);
        return @event;
    }

    async Task<Event?> IEventRepository.UpdateEventAsync(Guid id, Action<Event> update, CancellationToken cancellation)
    {
        if (await dbContext.Events.FindAsync([id], cancellation) is Event e)
        {
            update(e);
            await dbContext.SaveChangesAsync(cancellation);
            return e;
        }
        return null;
    }

    public async Task<Event?> DeleteEventAsync(Guid id, CancellationToken cancellation)
    {
        if (await dbContext.Events.FindAsync([id], cancellation) is Event @event)
        {
            dbContext.Events.Remove(@event);
            return (await dbContext.SaveChangesAsync(cancellation) > 0) ? @event : null;
        }
        return null;
    }

    async Task IEventRepository.ExecuteEventBookingAsync(
        Guid bookingId, Guid eventId, Guid userId,
        Func<EventBooking, bool> action, CancellationToken cancellation)
    {
        var eventBooking = await dbContext.EventBookings.FindAsync([bookingId], cancellation);

        if (eventBooking is null)
        {
            var @event = await dbContext.Events.FindAsync([eventId], cancellation);
            eventBooking = @event is not null ? new EventBooking(@event, bookingId) : new EventBooking(eventId, bookingId);
            dbContext.EventBookings.Add(eventBooking);
        }
        else
            await dbContext.Entry(eventBooking).Reference(ev => ev.Event).LoadAsync(cancellation);

        if (action(eventBooking))
        {
            eventBooking.UserId = userId;
            await dbContext.SaveChangesAsync(cancellation);
        }
    }

    IAsyncEnumerable<Event> IEventRepository.GetTopEventsByFillRate() 
        => _topQuery.Invoke(dbContext, 10);

    static readonly Func<EventsDbContext, int, IAsyncEnumerable<Event>> _topQuery = 
        EF.CompileAsyncQuery((EventsDbContext db, int count) => db.Events.AsNoTracking().OrderByDescending(e => e.FillRate).Take(count));

    static readonly Func<EventsDbContext, Guid, CancellationToken, Task<Event?>> _getEventById =
        EF.CompileAsyncQuery((EventsDbContext db, Guid id, CancellationToken cancellation) => db.Events.AsNoTracking().SingleOrDefault(e => e.Id == id));

}