using Microsoft.Extensions.DependencyInjection;
using OrchardCore.Modules;

namespace Buzz.OrchardCore.LiquidHelper;

public sealed class Startup : StartupBase
{
    public override void ConfigureServices(IServiceCollection services)
    {
        // Registrations will be added in subsequent phases:
        // Phase 2: Navbar display driver, resource manifest
        // Phase 4: Field settings display driver
        // Phase 5: Dictionary service
    }
}
