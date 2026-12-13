using System.ComponentModel.DataAnnotations;

namespace Common.Redis.Configuration;

public class RedisOptions
{
    [Required]
    [MinLength(1)]
    public string ConnectionString { get; set; } = string.Empty;

    [Required]
    [Range(1, int.MaxValue)]
    public int DefaultTtlSeconds { get; set; }
}
