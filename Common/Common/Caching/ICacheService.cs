namespace Common.Caching;

/// <summary>
/// Интерфейс подсистемы кеширования.
/// </summary>
public interface ICacheService
{
    /// <summary>
    /// Получить данные по ключу.
    /// </summary>
    /// <typeparam name="T"></typeparam>
    /// <param name="key"></param>
    /// <param name="ct"></param>
    /// <returns></returns>
    Task<T?> GetAsync<T>(string key, CancellationToken ct = default);
    /// <summary>
    /// Записать данные с ключом.
    /// </summary>
    /// <typeparam name="T"></typeparam>
    /// <param name="key"></param>
    /// <param name="value"></param>
    /// <param name="ttl"></param>
    /// <param name="ct"></param>
    /// <returns></returns>
    Task SetAsync<T>(string key, T value, TimeSpan? ttl = null, CancellationToken ct = default);
    /// <summary>
    /// Удалить данные по ключу.
    /// </summary>
    /// <param name="key"></param>
    /// <param name="ct"></param>
    /// <returns></returns>
    Task RemoveAsync(string key, CancellationToken ct = default);
}
