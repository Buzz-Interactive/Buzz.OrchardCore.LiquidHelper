using System.Threading.Tasks;
using Microsoft.Extensions.Localization;
using OrchardCore.Navigation;

namespace Buzz.OrchardCore.LiquidHelper;

public sealed class AdminMenu : AdminNavigationProvider
{
    internal readonly IStringLocalizer S;

    public AdminMenu(IStringLocalizer<AdminMenu> localizer)
    {
        S = localizer;
    }

    protected override ValueTask BuildAsync(NavigationBuilder builder)
    {
        builder
            .Add(S["Configuration"], configuration => configuration
                .Add(S["Settings"], settings => settings
                    .Add(S["Liquid Helper"], S["Liquid Helper"].PrefixPosition(), entry => entry
                        .AddClass("liquidhelper")
                        .Id("liquidhelper")
                        .Action("Index", "Admin", new { area = "OrchardCore.Settings", groupId = "liquidhelper" })
                        .Permission(LiquidHelperPermissions.ManageLiquidHelperSettings)
                        .LocalNav()
                    )
                )
            );

        return ValueTask.CompletedTask;
    }
}
