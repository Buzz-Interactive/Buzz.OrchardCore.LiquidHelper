using Buzz.OrchardCore.LiquidHelper.DisplayDrivers;
using Buzz.OrchardCore.LiquidHelper.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using OrchardCore.Admin.Models;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.ContentTypes.Editors;
using OrchardCore.Modules;
using OrchardCore.ResourceManagement;

namespace Buzz.OrchardCore.LiquidHelper;

public sealed class Startup : StartupBase
{
    public override void ConfigureServices(IServiceCollection services)
    {
        // Phase 2: Navbar display driver, resource manifest
        services.AddDisplayDriver<Navbar, LiquidHelperNavbarDisplayDriver>();
        services.AddTransient<IConfigureOptions<ResourceManagementOptions>, ResourceManagementOptionsConfiguration>();

        // Phase 4: Field settings display driver
        services.AddScoped<IContentPartFieldDefinitionDisplayDriver, LiquidHelperFieldSettingsDisplayDriver>();

        // Phase 5: Dictionary service
        services.AddScoped<ILiquidHelperDictionaryService, LiquidHelperDictionaryService>();
    }
}
