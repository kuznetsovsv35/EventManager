using EventsService.Domain;
using Microsoft.EntityFrameworkCore;

namespace EventsService.Database.Private;

internal static class Extensions
{
    public static Task<Event?> GetEventById(this EventsDbContext db, Guid id, CancellationToken cancellation)
        => _getEventById(db, id, cancellation);

    public static IAsyncEnumerable<Event> GetTopEvents(this EventsDbContext db, int count, CancellationToken cancellation)
        => _topQuery(db, count, cancellation);
    
    static readonly Func<EventsDbContext, int, CancellationToken, IAsyncEnumerable<Event>> _topQuery = 
        EF.CompileAsyncQuery<EventsDbContext, int, CancellationToken, Event>((db, count, cancellation) 
            => db.Events.AsNoTracking().OrderByDescending(e => e.FillRate).Take(count));

    static readonly Func<EventsDbContext, Guid, CancellationToken, Task<Event?>> _getEventById =
        EF.CompileAsyncQuery((EventsDbContext db, Guid id, CancellationToken cancellation) => db.Events.AsNoTracking().SingleOrDefault(e => e.Id == id));

}
