using System.Text.Json;
using Buzz.OrchardCore.LiquidHelper.Models;
using Buzz.OrchardCore.LiquidHelper.Services;
using Buzz.OrchardCore.LiquidHelper.ViewModels;
using OrchardCore.ContentManagement.Metadata.Models;
using OrchardCore.ContentTypes.Editors;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.Views;

namespace Buzz.OrchardCore.LiquidHelper.DisplayDrivers;

public sealed class ContentTypeDevToolsDisplayDriver : ContentTypeDefinitionDisplayDriver
{
    private readonly ILiquidHelperDictionaryService _dictionaryService;

    public ContentTypeDevToolsDisplayDriver(ILiquidHelperDictionaryService dictionaryService)
    {
        _dictionaryService = dictionaryService;
    }

    public override IDisplayResult Edit(ContentTypeDefinition contentTypeDefinition, BuildEditorContext context)
    {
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
        }).Location("Shortcuts:10");
    }
}
