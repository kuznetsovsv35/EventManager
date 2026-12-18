using System.Linq.Expressions;
using EventsService.Domain;

namespace EventsService.Application;

/// <summary>
/// Интерфейс репозитория событий.
/// </summary>
public interface IEventRepository
{
    /// <summary>
    /// Возвращает объект для получения списка событий (опционально фильтр)
    /// </summary>
    /// <param name="filter"></param>
    /// <returns></returns>
    IQueryable<Event> GetEvents(Expression<Func<Event, bool>>? filter = null);
    /// <summary>
    /// Возвращает событие по идентификатору.
    /// </summary>
    /// <param name="id"></param>
    /// <param name="cancellation"></param>
    /// <returns></returns>
    Task<Event?> GetEventAsync(Guid id, CancellationToken cancellation);
    /// <summary>
    /// Добавляет новое событие в репозиторий.
    /// </summary>
    /// <param name="event"></param>
    /// <param name="cancellation"></param>
    /// <returns></returns>
    Task<Event> AddEventAsync(Event @event, CancellationToken cancellation);
    /// <summary>
    /// Обновляет событие в репозитории.
    /// </summary>
    /// <param name="event"></param>
    /// <param name="cancellation"></param>
    /// <returns></returns>
    Task<Event?> UpdateEventAsync(Guid id, Action<Event> update, CancellationToken cancellation);
    /// <summary>
    /// Удаляет событие по идентификатору.
    /// </summary>
    /// <param name="id"></param>
    /// <param name="cancellation"></param>
    /// <returns></returns>
    Task<Event?> DeleteEventAsync(Guid id, CancellationToken cancellation);
    /// <summary>
    /// Выполнить действия с элементом журнала бронирования в контексте одной транзакции.
    /// </summary>
    /// <param name="action"></param>
    /// <param name="cancellation"></param>
    /// <returns></returns>
    Task<Event?> ExecuteEventBookingAsync(
        Guid bookingId,
        Guid eventId, Guid userId,
        Func<EventBooking, bool> action, CancellationToken cancellation);
    /// <summary>
    /// Возвращает объект для получения популярных событий по убыванию коэффициента заполнения.
    /// </summary>
    /// <param name="cancellation"></param>
    /// <returns></returns>
    IAsyncEnumerable<Event> GetTopEventsByFillRate(int count, CancellationToken cancellationToken);
}