using System.ComponentModel.DataAnnotations;

namespace Common.Kafka.Configuration;

public class EventConsumerConfig<T> : ConfigBase
{
    [Required]
    [MinLength(1)]
    public string ConsumerGroup { get; set; } = string.Empty;
}
