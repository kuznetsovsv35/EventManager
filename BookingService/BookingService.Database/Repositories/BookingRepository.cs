using System.Runtime.CompilerServices;
using BookingService.Application;
using BookingService.Database.Private;
using BookingService.Domain;

namespace BookingService.Database.Repositories;

/// <summary>
/// Реализация интерфейса репозитория броней.
/// </summary>
/// <param name="dbContext"></param>
public class BookingRepository(BookingsDbContext dbContext) : IBookingRepository
{
    async Task IBookingRepository.AddBookingAsync(Booking booking, CancellationToken cancellation)
    {
        dbContext.Bookings.Add(booking);
        await dbContext.SaveChangesAsync(cancellation);
    }

    Task<Booking?> IBookingRepository.GetBookingAsync(Guid id, CancellationToken cancellation)
        => dbContext.GetBookingAsync(id, cancellation);

    async Task IBookingRepository.UpdateBookingStatusAsync(Booking booking, CancellationToken cancellation)
    {
        dbContext.Bookings.Update(booking);
        await dbContext.SaveChangesAsync(cancellation);
    }

    async IAsyncEnumerable<IEnumerable<Booking>> IBookingRepository.GetPendingBookingsAsync(int chunkSize, [EnumeratorCancellation] CancellationToken cancellation)
    {
        if (chunkSize <= 0)
            throw new ArgumentException("Chunk size must be greater than 0", nameof(chunkSize));

        var pendingBookings = dbContext
            .GetPendingBookingsAsync()
            .WithCancellation(cancellation);

        var chunk = new List<Booking>(chunkSize);
        await foreach (var item in pendingBookings)
        {
            chunk.Add(item);
            if (chunk.Count == chunkSize)
            {
                yield return chunk;
                chunk = new(chunkSize);
            }
        }

        if (chunk.Count > 0)
            yield return chunk;
    }

    Task<int> IBookingRepository.GetUserActiveBookingCountAsync(Guid userId, CancellationToken cancellation)
        => dbContext.GetUserActiveBookingCountAsync(userId, cancellation);
}