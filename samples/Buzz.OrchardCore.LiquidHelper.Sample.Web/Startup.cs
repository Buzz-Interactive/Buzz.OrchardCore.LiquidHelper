using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Buzz.OrchardCore.LiquidHelper.Sample.Web;

public class Startup(IHostEnvironment env)
{
    public void ConfigureServices(IServiceCollection services)
    {
        var builder = services.AddOrchardCms();
        if (env.IsDevelopment())
        {
            builder.AddSetupFeatures("OrchardCore.AutoSetup");
        }

        // Note: The SampleLiquidHelperProvider is registered in LiquidHelperStartup.cs
        // using [RequireFeatures("Buzz.OrchardCore.LiquidHelper")] so it only loads
        // when the Liquid Helper module is enabled.
    }

    public void Configure(IApplicationBuilder app, IHostEnvironment env)
    {
        if (env.IsDevelopment())
        {
            app.UseDeveloperExceptionPage();
        }

        app.UseStaticFiles();
        app.UseOrchardCore();
    }
}
