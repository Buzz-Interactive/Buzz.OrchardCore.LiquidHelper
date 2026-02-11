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

        // OC 2.2.1 only ships Vue 2. We bundle Vue 3 here so the local path
        // resolves in development mode (UseCdn=false). On pages that also load
        // Vue 2 (e.g. Forms), the version pin ("vuejs:3") ensures each script
        // captures the correct Vue in its closure.
        // TODO: Remove bundled Vue 3 once OC ships it in a stable release.
        _manifest
            .DefineScript("vuejs")
            .SetUrl(
                "~/Buzz.OrchardCore.LiquidHelper/Scripts/vue.global.prod.js",
                "~/Buzz.OrchardCore.LiquidHelper/Scripts/vue.global.js")
            .SetCdn(
                "https://cdn.jsdelivr.net/npm/vue@3.5.13/dist/vue.global.prod.js",
                "https://cdn.jsdelivr.net/npm/vue@3.5.13/dist/vue.global.js")
            .SetVersion("3.5.13");

        _manifest
            .DefineScript("liquid-helper")
            .SetUrl("~/Buzz.OrchardCore.LiquidHelper/Scripts/liquid-helper.js")
            .SetDependencies("vuejs:3")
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
