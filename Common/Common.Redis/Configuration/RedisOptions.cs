using System.ComponentModel.DataAnnotations;

namespace Common.Redis.Configuration;

public sealed class RedisOptions
{
    [Required]
    [MinLength(1)]
    public string ConnectionString { get; set; } = string.Empty;

    [Range(0, int.MaxValue)]
    public int ConnectTimeoutMilliseconds { get; set; } = 5000;

    [Range(0, 20)]
    public int ConnectRetry { get; set; } = 3;

    [Required]
    [Range(1, int.MaxValue)]
    public int DefaultTtlSeconds { get; set; }
}
