using Common.Kafka.Configuration;
using Common.Kafka.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Common.Kafka.DI;

public static class DependencyInjection
{
    public static IServiceCollection AddEventConsumer<TContract, TSubscriber>(this IServiceCollection services) where TSubscriber : class, IEventSubscriber<TContract>
        => services
            .AddOptions<EventConsumerConfig<TContract>>()
                .BindConfiguration(nameof(Kafka))
                .ValidateDataAnnotations()
                .ValidateOnStart()            
                .Services
            
            .AddSingleton<IEventSubscriber<TContract>, TSubscriber>()
            .AddHostedService<EventConsumer<TContract>>();

    public static IServiceCollection AddEventPublisher(this IServiceCollection services)
        => services
            .AddOptions<EventPublisherConfig>()
                .BindConfiguration(nameof(Kafka))
                .ValidateDataAnnotations()
                .ValidateOnStart()
                .Services

            .AddSingleton<IEventPublisher, EventPublisher>();
}
