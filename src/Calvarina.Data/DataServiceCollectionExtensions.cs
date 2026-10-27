using Calvarina.Data.Stores;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Calvarina.Data;

public static class DataServiceCollectionExtensions
{
    /// <summary>Registra database e store. <paramref name="databasePath"/> = percorso del file .db.</summary>
    public static IServiceCollection AddCalvarinaData(this IServiceCollection services, string databasePath)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(databasePath))!);
        services.AddDbContextFactory<CalvarinaDbContext>(o => o.UseSqlite($"Data Source={databasePath}"));
        services.AddSingleton<DatabaseInitializer>();
        services.AddSingleton<TeamStore>();
        services.AddSingleton<CardStore>();
        services.AddSingleton<SettingsStore>();
        services.AddSingleton<CredentialStore>();
        services.AddSingleton<ConsoleBrowserStore>();
        services.AddSingleton<GameHistoryStore>();
        services.AddSingleton<StatisticsQuery>();
        return services;
    }
}
