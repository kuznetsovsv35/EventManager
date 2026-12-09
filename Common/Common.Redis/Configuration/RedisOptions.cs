namespace Common.Redis.Configuration;

public class RedisOptions
{
    public string ConnectionString { get; set; } = string.Empty;

    public int DefaultTtlSeconds { get; set; }
}
