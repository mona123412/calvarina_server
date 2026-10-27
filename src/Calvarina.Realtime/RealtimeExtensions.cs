using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Calvarina.Realtime;

public static class RealtimeExtensions
{
    public static IServiceCollection AddCalvarinaRealtime(this IServiceCollection services)
    {
        services.AddSingleton<ConnectionRegistry>();
        services.AddSingleton<RealtimeBroadcaster>();
        services.AddSingleton<RealtimeServer>();
        return services;
    }

    public static IEndpointConventionBuilder MapCalvarinaRealtime(this IEndpointRouteBuilder endpoints, string path = "/ws") =>
        endpoints.Map(path, context => context.RequestServices.GetRequiredService<RealtimeServer>().HandleAsync(context));
}
