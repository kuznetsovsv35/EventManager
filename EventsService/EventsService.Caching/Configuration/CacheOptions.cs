using System.ComponentModel.DataAnnotations;

namespace EventsService.Caching.Configuration;

public class CacheOptions
{
    [Required]
    [Range(1, int.MaxValue)]    
    public int EventTtlSeconds { get; set; }
    
    [Required]
    [Range(1, int.MaxValue)]
    public int TopEventsTtlSeconds { get; set; }
}
