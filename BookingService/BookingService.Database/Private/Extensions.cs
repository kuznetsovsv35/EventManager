using BookingService.Domain;
using Microsoft.EntityFrameworkCore;

namespace BookingService.Database.Private;

public static class Extensions
{
    public static IAsyncEnumerable<Booking> GetPendingBookingsAsync(this BookingsDbContext db) => _pendingQuery(db);

    public static Task<Booking?> GetBookingAsync(this BookingsDbContext db, Guid id, CancellationToken cancellation)
        => _getBookingById(db, id, cancellation);

    public static Task<int> GetUserActiveBookingCountAsync(this BookingsDbContext db, Guid userId, CancellationToken cancellation)
        => _userActiveBookingCount(db, userId, cancellation);
    
    static readonly Func<BookingsDbContext, IAsyncEnumerable<Booking>> _pendingQuery = 
        EF.CompileAsyncQuery<BookingsDbContext, Booking>(db => db.Bookings
            .AsNoTracking()
            .Where(b => b.Status == BookingStatus.Pending)
            .OrderBy(b => b.CreatedAt));

    static readonly Func<BookingsDbContext, Guid, CancellationToken, Task<Booking?>> _getBookingById =
        EF.CompileAsyncQuery((BookingsDbContext db, Guid id, CancellationToken cancellation) 
            => db.Bookings.AsNoTracking().SingleOrDefault(b => b.Id == id));

    static readonly Func<BookingsDbContext, Guid, CancellationToken, Task<int>> _userActiveBookingCount =
        EF.CompileAsyncQuery((BookingsDbContext db, Guid userId, CancellationToken cancellation) => db.Bookings
            .Count(b => b.UserId == userId && b.Status == BookingStatus.Pending));
}
