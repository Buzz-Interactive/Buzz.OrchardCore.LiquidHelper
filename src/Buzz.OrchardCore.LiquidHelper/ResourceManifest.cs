using Microsoft.Extensions.Options;
using OrchardCore.ResourceManagement;

namespace Buzz.OrchardCore.LiquidHelper;

public sealed class ResourceManagementOptionsConfiguration
    : IConfigureOptions<ResourceManagementOptions>
{
    private static readonly ResourceManifest _manifest;

    static ResourceManagementOptionsConfiguration()
    {
        _manifest = new ResourceManifest();

        _manifest
            .DefineScript("liquid-helper")
            .SetUrl(
                "~/Buzz.OrchardCore.LiquidHelper/Scripts/liquid-helper.min.js",
                "~/Buzz.OrchardCore.LiquidHelper/Scripts/liquid-helper.js")
            .SetVersion("1.0.0");

        _manifest
            .DefineStyle("liquid-helper")
            .SetUrl("~/Buzz.OrchardCore.LiquidHelper/Styles/liquid-helper.css")
            .SetVersion("1.0.0");

        _manifest
            .DefineScript("liquid-helper-devtools")
            .SetUrl("~/Buzz.OrchardCore.LiquidHelper/Scripts/liquid-helper-devtools.js")
            .SetVersion("1.0.0");
    }

    public void Configure(ResourceManagementOptions options)
    {
        options.ResourceManifests.Add(_manifest);
    }
}
