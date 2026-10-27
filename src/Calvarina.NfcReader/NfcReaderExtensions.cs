using Microsoft.Extensions.DependencyInjection;

namespace Calvarina.NfcReader;

public static class NfcReaderExtensions
{
    public static IServiceCollection AddCalvarinaNfcReader(this IServiceCollection services)
    {
        services.AddSingleton<PcscNfcReaderService>();
        services.AddSingleton<INfcReaderService>(sp => sp.GetRequiredService<PcscNfcReaderService>());
        services.AddHostedService(sp => sp.GetRequiredService<PcscNfcReaderService>());
        return services;
    }
}
