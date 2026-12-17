using System.Linq.Expressions;
using EventsService.Application.DTO;
using EventsService.Domain;

namespace EventsService.Application;

/// <summary>
/// Кешированный репозиторий.
/// </summary>
public interface IEventCachedRepository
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
    Task<EventOutputData?> GetEventAsync(Guid id, CancellationToken cancellation);
    /// <summary>
    /// Добавляет новое событие в репозиторий.
    /// </summary>
    /// <param name="event"></param>
    /// <param name="cancellation"></param>
    /// <returns></returns>
    Task<EventOutputData> AddEventAsync(Event @event, CancellationToken cancellation);
    /// <summary>
    /// Обновляет событие в репозитории.
    /// </summary>
    /// <param name="event"></param>
    /// <param name="cancellation"></param>
    /// <returns></returns>
    Task<EventOutputData?> UpdateEventAsync(Guid id, Action<Event> update, CancellationToken cancellation);
    /// <summary>
    /// Удаляет событие по идентификатору.
    /// </summary>
    /// <param name="id"></param>
    /// <param name="cancellation"></param>
    /// <returns></returns>
    Task<EventOutputData?> DeleteEventAsync(Guid id, CancellationToken cancellation);
    /// <summary>
    /// Выполнить действия с элементом журнала бронирования в контексте одной транзакции.
    /// </summary>
    /// <param name="action"></param>
    /// <param name="cancellation"></param>
    /// <returns></returns>
    Task<EventOutputData?> ExecuteEventBookingAsync(
        Guid bookingId,
        Guid eventId, Guid userId,
        Func<EventBooking, bool> action, CancellationToken cancellation);
    /// <summary>
    /// Возвращает объект для получения популярных событий по убыванию коэффициента заполнения.
    /// </summary>
    /// <param name="cancellation"></param>
    /// <returns></returns>
    IAsyncEnumerable<EventOutputData> GetTopEventsByFillRate(int count, CancellationToken cancellationToken);    
}
