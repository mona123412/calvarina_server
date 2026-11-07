using Microsoft.Extensions.DependencyInjection;

namespace Calvarina.HostControl;

public static class HostControlExtensions
{
    public static IServiceCollection AddCalvarinaHostControl(this IServiceCollection services) =>
        services.AddSingleton<IHostPowerService, RaspberryPiPowerService>();
}
