using Common.Contracts.Kafka;
using Common.Kafka.DI;
using EventsService.Kafka.Services;
using Microsoft.Extensions.DependencyInjection;

namespace EventsService.Kafka.DI;

public static class DependencyInjection
{
    public static IServiceCollection ConfigureKafka(this IServiceCollection services)
        => services.AddEventConsumer<BookingActionMessage, BookingActionSubscriber>();
}
