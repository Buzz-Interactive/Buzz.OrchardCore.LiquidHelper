using System.Threading.Tasks;
using Buzz.OrchardCore.LiquidHelper.Models;
using Buzz.OrchardCore.LiquidHelper.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using OrchardCore.DisplayManagement.Entities;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.Views;
using OrchardCore.Settings;

namespace Buzz.OrchardCore.LiquidHelper.DisplayDrivers;

public sealed class LiquidHelperSettingsDisplayDriver : SiteDisplayDriver<LiquidHelperSettings>
{
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly IAuthorizationService _authorizationService;

    protected override string SettingsGroupId => "liquidhelper";

    public LiquidHelperSettingsDisplayDriver(
        IHttpContextAccessor httpContextAccessor,
        IAuthorizationService authorizationService)
    {
        _httpContextAccessor = httpContextAccessor;
        _authorizationService = authorizationService;
    }

    public override async Task<IDisplayResult> EditAsync(ISite site, LiquidHelperSettings settings, BuildEditorContext context)
    {
        var user = _httpContextAccessor.HttpContext?.User;

        if (!await _authorizationService.AuthorizeAsync(user, LiquidHelperPermissions.ManageLiquidHelperSettings))
        {
            return null;
        }

        return Initialize<LiquidHelperSettingsViewModel>("LiquidHelperSettings_Edit", model =>
        {
            model.ShowFilters = settings.ShowFilters;
            model.ShowTags = settings.ShowTags;
            model.ShowContentFields = settings.ShowContentFields;
            model.ShowExtensions = settings.ShowExtensions;
            model.ShowUndocumented = settings.ShowUndocumented;
            model.ShowCopyJson = settings.ShowCopyJson;
            model.ShowGenerateLiquid = settings.ShowGenerateLiquid;
        }).Location("Content:3")
        .OnGroup(SettingsGroupId);
    }

    public override async Task<IDisplayResult> UpdateAsync(ISite site, LiquidHelperSettings settings, UpdateEditorContext context)
    {
        var user = _httpContextAccessor.HttpContext?.User;

        if (!await _authorizationService.AuthorizeAsync(user, LiquidHelperPermissions.ManageLiquidHelperSettings))
        {
            return null;
        }

        var model = new LiquidHelperSettingsViewModel();

        await context.Updater.TryUpdateModelAsync(model, Prefix);

        settings.ShowFilters = model.ShowFilters;
        settings.ShowTags = model.ShowTags;
        settings.ShowContentFields = model.ShowContentFields;
        settings.ShowExtensions = model.ShowExtensions;
        settings.ShowUndocumented = model.ShowUndocumented;
        settings.ShowCopyJson = model.ShowCopyJson;
        settings.ShowGenerateLiquid = model.ShowGenerateLiquid;

        return await EditAsync(site, settings, context);
    }
}
