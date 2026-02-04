using System.Threading.Tasks;
using Buzz.OrchardCore.LiquidHelper.Models;
using Buzz.OrchardCore.LiquidHelper.ViewModels;
using OrchardCore.ContentManagement.Metadata.Models;
using OrchardCore.ContentTypes.Editors;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.Views;

namespace Buzz.OrchardCore.LiquidHelper.DisplayDrivers;

public sealed class LiquidHelperFieldSettingsDisplayDriver
    : ContentPartFieldDefinitionDisplayDriver
{
    public override IDisplayResult Edit(
        ContentPartFieldDefinition model,
        BuildEditorContext context)
    {
        return Initialize<LiquidHelperFieldSettingsViewModel>(
            "LiquidHelperFieldSettings_Edit",
            viewModel =>
            {
                var settings = model.GetSettings<LiquidHelperFieldSettings>();
                viewModel.IncludeInHelper = settings.IncludeInHelper;
            })
            .Location("Content:11");
    }

    public override async Task<IDisplayResult> UpdateAsync(
        ContentPartFieldDefinition model,
        UpdatePartFieldEditorContext context)
    {
        var viewModel = new LiquidHelperFieldSettingsViewModel();
        await context.Updater.TryUpdateModelAsync(viewModel, Prefix);

        context.Builder.WithSettings(new LiquidHelperFieldSettings
        {
            IncludeInHelper = viewModel.IncludeInHelper,
        });

        return Edit(model, context);
    }
}
