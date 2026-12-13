using EventsService.Domain;
using Microsoft.EntityFrameworkCore;

namespace EventsService.Database.Private;

internal static class Extensions
{
    public static Task<Event?> GetEventById(this EventsDbContext db, Guid id, CancellationToken cancellation)
        => _getEventById(db, id, cancellation);

    public static IAsyncEnumerable<Event> GetTopEvents(this EventsDbContext db, int count)
        => _topQuery(db, count);
    
    static readonly Func<EventsDbContext, int, IAsyncEnumerable<Event>> _topQuery = 
        EF.CompileAsyncQuery((EventsDbContext db, int count) => db.Events.AsNoTracking().OrderByDescending(e => e.FillRate).Take(count));

    static readonly Func<EventsDbContext, Guid, CancellationToken, Task<Event?>> _getEventById =
        EF.CompileAsyncQuery((EventsDbContext db, Guid id, CancellationToken cancellation) => db.Events.AsNoTracking().SingleOrDefault(e => e.Id == id));

}
