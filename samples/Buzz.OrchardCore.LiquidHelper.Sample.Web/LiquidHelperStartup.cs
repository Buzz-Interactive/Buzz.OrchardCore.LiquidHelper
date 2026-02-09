using Buzz.OrchardCore.LiquidHelper.Services;
using Microsoft.Extensions.DependencyInjection;
using OrchardCore.Modules;

namespace Buzz.OrchardCore.LiquidHelper.Sample.Web;

/// <summary>
/// Conditional startup that only runs when Buzz.OrchardCore.LiquidHelper is enabled.
/// This pattern allows modules to optionally integrate with Liquid Helper without
/// breaking if it's not installed or enabled.
/// </summary>
[RequireFeatures("Buzz.OrchardCore.LiquidHelper")]
public sealed class LiquidHelperStartup : StartupBase
{
    public override void ConfigureServices(IServiceCollection services)
    {
        services.AddScoped<ILiquidHelperItemProvider, SampleLiquidHelperProvider>();
    }
}
