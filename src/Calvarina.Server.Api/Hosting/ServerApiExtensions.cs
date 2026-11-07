using Calvarina.Data;
using Calvarina.Domain.Engine;
using Calvarina.Domain.Time;
using Calvarina.HostControl;
using Calvarina.NfcReader;
using Calvarina.Realtime;
using Calvarina.Security.Passwords;
using Calvarina.Security.Sessions;
using Calvarina.Server.Api.Auth;
using Calvarina.Server.Api.Endpoints;
using Calvarina.Server.Api.Realtime;
using Calvarina.Server.Api.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Calvarina.Server.Api.Hosting;

public static class ServerApiExtensions
{
    public static IServiceCollection AddCalvarinaServerApi(this IServiceCollection services, CalvarinaServerOptions options)
    {
        services.AddSingleton(options);
        services.Configure<JsonOptions>(o => o.SerializerOptions.PropertyNameCaseInsensitive = true);

        services.AddSingleton<ServerClock>();
        services.AddSingleton<IGameClock>(sp => sp.GetRequiredService<ServerClock>());
        services.AddSingleton<IRealtimeClock>(sp => sp.GetRequiredService<ServerClock>());
        services.AddSingleton<GameEngine>();

        services.AddCalvarinaData(options.DatabasePath);
        services.AddCalvarinaRealtime();
        services.AddCalvarinaNfcReader();
        services.AddCalvarinaHostControl();

        services.AddSingleton<IPasswordHasher, Argon2PasswordHasher>();
        services.AddSingleton<AdminSessionStore>();
        services.AddSingleton<LoginThrottle>();
        services.AddSingleton<ConsoleTicketStore>();
        services.AddSingleton<AdminAuthService>();
        services.AddSingleton<ConsoleAccessService>();

        services.AddSingleton<ConfigurationService>();
        services.AddSingleton<SnapshotPublisher>();
        services.AddSingleton<CardDistributionService>();
        services.AddSingleton<GameEventRelay>();
        services.AddSingleton<IRealtimeMessageHandler, GameMessageHandler>();
        services.AddHostedService<GameTickService>();
        return services;
    }

    /// <summary>Crea il database, carica la configurazione nel motore e collega gli eventi.</summary>
    public static async Task InitializeCalvarinaAsync(this WebApplication app)
    {
        await app.Services.GetRequiredService<DatabaseInitializer>().InitializeAsync();
        await app.Services.GetRequiredService<AdminAuthService>().LoadAsync();
        await app.Services.GetRequiredService<ConfigurationService>().LoadAllAsync();
        app.Services.GetRequiredService<SnapshotPublisher>().Attach();
        app.Services.GetRequiredService<GameEventRelay>().Attach();
    }

    public static IEndpointRouteBuilder MapCalvarinaServerApi(this IEndpointRouteBuilder app)
    {
        app.MapCalvarinaRealtime("/ws");
        app.MapPublicEndpoints();
        app.MapAuthEndpoints();
        app.MapConsoleEndpoints();

        var admin = app.MapGroup("/api/admin").AddEndpointFilter<AdminAuthFilter>();
        admin.MapAdminSettingsEndpoints();
        admin.MapAdminTeamsEndpoints();
        admin.MapAdminGameEndpoints();
        admin.MapAdminDevicesEndpoints();
        admin.MapAdminCardsEndpoints();
        admin.MapAdminReaderEndpoints();
        admin.MapAdminHistoryEndpoints();
        admin.MapAdminPasswordEndpoints();
        admin.MapAdminConsoleEndpoints();
        admin.MapAdminSystemEndpoints();
        return app;
    }
}
