using Microsoft.Extensions.DependencyInjection;
using OS.Interfaces.Events;
using OS.Interfaces.Services;
using OS.Services.Events;

namespace OS.Services.DependencyInjection;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddOsServices(this IServiceCollection services)
    {
        services.AddScoped<IGrzybobranieService, GrzybobranieService>();
        services.AddScoped<IGrzybiarzService, GrzybiarzService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IZadanieService, ZadanieService>();
        services.AddScoped<IChatService, ChatService>();
        services.AddScoped<IDomainEventPublisher, DomainEventPublisher>();

        return services;
    }
}
