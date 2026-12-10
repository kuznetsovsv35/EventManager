using BookingService.Application;
using BookingService.Kafka.Services;
using Common.Kafka.DI;
using Microsoft.Extensions.DependencyInjection;

namespace BookingService.Kafka.DI;

public static class DependencyInjection
{
    public static IServiceCollection ConfigureKafka(this IServiceCollection services)
        => services
        .AddEventPublisher()
        .AddSingleton<IEventsServiceNotifier, EventsServiceNotifier>();
}
