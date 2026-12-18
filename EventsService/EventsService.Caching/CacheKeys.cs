namespace EventsService.Caching;

public static class CacheKeys
{
    public static string EventKey(Guid id) => $"event:{id}";
    public static string TopEventsKey(int count) => $"events:top{count}";

}
