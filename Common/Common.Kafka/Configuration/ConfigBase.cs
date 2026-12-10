using System.ComponentModel.DataAnnotations;

namespace Common.Kafka.Configuration;

public class ConfigBase
{
    [Required]
    [MinLength(1)]
    public string BootstrapServers { get; set; } = string.Empty;

    [Required]
    [MinLength(1)]
    public string Topic { get; set; } = string.Empty;
}

