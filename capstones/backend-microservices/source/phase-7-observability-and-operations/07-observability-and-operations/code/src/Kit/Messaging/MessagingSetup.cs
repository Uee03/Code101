using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Code101.Kit;

public static class MessagingSetup
{
    private static IServiceCollection AddRabbit(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<RabbitOptions>(configuration.GetSection("Rabbit"));
        services.TryAddSingleton<RabbitConnection>();
        return services;
    }

    // Turns on the relay: this service publishes the events it writes to its outbox table.
    public static IServiceCollection AddKitPublisher<TDb>(this IServiceCollection services, IConfiguration configuration)
        where TDb : ServiceDbContext
    {
        services.AddRabbit(configuration);
        services.Configure<OutboxOptions>(configuration.GetSection("Outbox"));
        services.TryAddSingleton<RabbitPublisher>();
        services.AddHostedService<OutboxRelay<TDb>>();
        return services;
    }

    // Turns on the consumer: this service reads its queue and calls the registered IMessageHandler<TDb> classes.
    public static IServiceCollection AddKitConsumer<TDb>(this IServiceCollection services, IConfiguration configuration)
        where TDb : ServiceDbContext
    {
        services.AddRabbit(configuration);
        services.TryAddSingleton<ConsumerStatus>();
        services.AddSingleton<IReadinessProbe, ConsumerReadinessProbe>();
        services.AddHostedService<ConsumerHost<TDb>>();
        return services;
    }
}
