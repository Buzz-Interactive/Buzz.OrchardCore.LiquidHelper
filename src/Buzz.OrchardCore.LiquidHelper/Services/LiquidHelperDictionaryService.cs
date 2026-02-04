using System.Collections.Generic;
using System.Text.Json;
using System.Threading.Tasks;
using Buzz.OrchardCore.LiquidHelper.Models;
using OrchardCore.ContentManagement.Metadata;
using OrchardCore.ContentManagement.Metadata.Models;
using OrchardCore.Modules;

namespace Buzz.OrchardCore.LiquidHelper.Services;

public sealed class LiquidHelperDictionaryService : ILiquidHelperDictionaryService
{
    private readonly IContentDefinitionManager _contentDefinitionManager;
    private readonly IApplicationContext _applicationContext;

    private static IReadOnlyList<LiquidFilterInfo> _cachedFilters;
    private static IReadOnlyList<LiquidTagInfo> _cachedTags;
    private static readonly object _cacheLock = new();

    private static readonly Dictionary<string, string[]> FieldPropertyMap = new()
    {
        ["TextField"] = ["Text"],
        ["HtmlField"] = ["Html"],
        ["NumericField"] = ["Value"],
        ["BooleanField"] = ["Value"],
        ["DateField"] = ["Value"],
        ["DateTimeField"] = ["Value"],
        ["TimeField"] = ["Value"],
        ["LinkField"] = ["Url", "Text"],
        ["ContentPickerField"] = ["ContentItemIds"],
        ["MediaField"] = ["Paths"],
        ["TaxonomyField"] = ["TermContentItemIds"],
        ["MultiTextField"] = ["Values"],
        ["UserPickerField"] = ["UserIds"],
        ["LocalizationSetContentPickerField"] = ["LocalizationSets"],
    };

    public LiquidHelperDictionaryService(
        IContentDefinitionManager contentDefinitionManager,
        IApplicationContext applicationContext)
    {
        _contentDefinitionManager = contentDefinitionManager;
        _applicationContext = applicationContext;
    }

    public async Task<LiquidHelperApiResponse> GetDictionaryAsync()
    {
        var (filters, tags) = LoadStaticManifest();
        var contentFields = await GetContentFieldPathsAsync();

        return new LiquidHelperApiResponse
        {
            Filters = filters,
            Tags = tags,
            ContentFields = contentFields,
        };
    }

    private (IReadOnlyList<LiquidFilterInfo>, IReadOnlyList<LiquidTagInfo>) LoadStaticManifest()
    {
        if (_cachedFilters is not null && _cachedTags is not null)
        {
            return (_cachedFilters, _cachedTags);
        }

        lock (_cacheLock)
        {
            if (_cachedFilters is not null && _cachedTags is not null)
            {
                return (_cachedFilters, _cachedTags);
            }

            var module = _applicationContext.Application
                .GetModule("Buzz.OrchardCore.LiquidHelper");
            var fileInfo = module.GetFileInfo("wwwroot/liquid-manifest.json");

            using var stream = fileInfo.CreateReadStream();
            var manifest = JsonSerializer.Deserialize<JsonManifest>(stream,
                new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true,
                });

            _cachedFilters = manifest?.Filters?.AsReadOnly()
                ?? (IReadOnlyList<LiquidFilterInfo>)[];
            _cachedTags = manifest?.Tags?.AsReadOnly()
                ?? (IReadOnlyList<LiquidTagInfo>)[];

            return (_cachedFilters, _cachedTags);
        }
    }

    private async Task<IReadOnlyList<ContentTypeFieldPath>> GetContentFieldPathsAsync()
    {
        var result = new List<ContentTypeFieldPath>();
        var types = await _contentDefinitionManager.ListTypeDefinitionsAsync();

        foreach (var type in types)
        {
            foreach (var part in type.Parts)
            {
                foreach (var field in part.PartDefinition.Fields)
                {
                    var settings = field.GetSettings<LiquidHelperFieldSettings>();

                    if (!settings.IncludeInHelper)
                    {
                        continue;
                    }

                    var fieldTypeName = field.FieldDefinition.Name;

                    if (!FieldPropertyMap.TryGetValue(fieldTypeName, out var properties))
                    {
                        properties = ["Text"];
                    }

                    foreach (var prop in properties)
                    {
                        var basePath = $"{part.Name}.{field.Name}.{prop}";

                        result.Add(new ContentTypeFieldPath
                        {
                            ContentType = type.Name,
                            ContentTypeDisplayName = type.DisplayName,
                            PartName = part.Name,
                            PartDisplayName = part.DisplayName(),
                            FieldName = field.Name,
                            FieldDisplayName = field.DisplayName(),
                            FieldType = fieldTypeName,
                            PropertyName = prop,
                            TemplatePath = $"Model.ContentItem.Content.{basePath}",
                            WorkflowPath = $"ContentItem.Content.{basePath}",
                        });
                    }
                }
            }
        }

        return result.AsReadOnly();
    }

    private sealed class JsonManifest
    {
        public List<LiquidFilterInfo> Filters { get; set; }
        public List<LiquidTagInfo> Tags { get; set; }
    }
}
