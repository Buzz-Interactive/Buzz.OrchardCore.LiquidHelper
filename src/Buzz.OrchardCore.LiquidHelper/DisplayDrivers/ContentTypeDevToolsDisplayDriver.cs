using System.Text.Json;
using System.Threading.Tasks;
using Buzz.OrchardCore.LiquidHelper.Models;
using Buzz.OrchardCore.LiquidHelper.Services;
using Buzz.OrchardCore.LiquidHelper.ViewModels;
using OrchardCore.ContentManagement.Metadata.Models;
using OrchardCore.ContentTypes.Editors;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.Views;
using OrchardCore.Entities;
using OrchardCore.Settings;

namespace Buzz.OrchardCore.LiquidHelper.DisplayDrivers;

public sealed class ContentTypeDevToolsDisplayDriver : ContentTypeDefinitionDisplayDriver
{
    private readonly ILiquidHelperDictionaryService _dictionaryService;
    private readonly ISiteService _siteService;

    public ContentTypeDevToolsDisplayDriver(
        ILiquidHelperDictionaryService dictionaryService,
        ISiteService siteService)
    {
        _dictionaryService = dictionaryService;
        _siteService = siteService;
    }

    public override async Task<IDisplayResult> EditAsync(ContentTypeDefinition contentTypeDefinition, BuildEditorContext context)
    {
        var site = await _siteService.GetSiteSettingsAsync();
        var settings = site.As<LiquidHelperSettings>();

        if (!settings.ShowCopyJson && !settings.ShowGenerateLiquid)
        {
            return null;
        }

        var fieldPropertyMap = _dictionaryService.GetFieldPropertyMap();
        var partPropertyMap = _dictionaryService.GetPartPropertyMap();

        var structure = new ContentTypeStructure
        {
            ContentType = contentTypeDefinition.Name,
        };

        foreach (var part in contentTypeDefinition.Parts)
        {
            var partTypeName = part.PartDefinition.Name;

            partPropertyMap.TryGetValue(partTypeName, out var partProperties);

            var partStructure = new ContentTypePartStructure
            {
                PartName = part.Name,
                PartType = partTypeName,
                Properties = partProperties,
            };

            foreach (var field in part.PartDefinition.Fields)
            {
                var fieldTypeName = field.FieldDefinition.Name;

                if (!fieldPropertyMap.TryGetValue(fieldTypeName, out var properties))
                {
                    properties = ["Text"];
                }

                partStructure.Fields.Add(new ContentTypeFieldStructure
                {
                    FieldName = field.Name,
                    FieldType = fieldTypeName,
                    Properties = properties,
                });
            }

            structure.Parts.Add(partStructure);
        }

        var json = JsonSerializer.Serialize(structure, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = false,
        });

        return Initialize<ContentTypeDevToolsViewModel>("ContentTypeDevTools_Edit", model =>
        {
            model.ContentTypeDataJson = json;
            model.ShowCopyJson = settings.ShowCopyJson;
            model.ShowGenerateLiquid = settings.ShowGenerateLiquid;
        }).Location("Shortcuts:10");
    }
}
