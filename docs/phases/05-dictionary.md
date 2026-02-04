# Phase 5: Dictionary Service

## Goal
Create the service that aggregates all Liquid helper data: static filters/tags from a JSON manifest file, and dynamic content type field paths from `IContentDefinitionManager` (filtered by opt-in settings from Phase 4).

## Checklist
- [ ] Create `wwwroot/liquid-manifest.json` with filter/tag data
- [ ] Create `Services/ILiquidHelperDictionaryService.cs`
- [ ] Create `Services/LiquidHelperDictionaryService.cs`
- [ ] Register service in `Startup.cs`
- [ ] Service returns correct data (unit-testable)

## Depends On
- Phase 3 (Data Models)
- Phase 4 (Field Settings)

## Files to Create

### 1. `wwwroot/liquid-manifest.json`

A static JSON file containing all Liquid filters and tags. This is loaded once and cached. See `docs/reference/liquid-filters.md` for the complete reference data to populate this file.

**Structure**:
```json
{
  "filters": [
    {
      "name": "slugify",
      "description": "Converts a string to a URL-safe slug.",
      "syntax": "{{ value | slugify }}",
      "example": "{{ \"Hello World\" | slugify }} → hello-world",
      "category": "String",
      "source": "Fluid"
    }
  ],
  "tags": [
    {
      "name": "assign",
      "description": "Assigns a value to a variable.",
      "syntax": "{% assign variable = value %}",
      "example": "{% assign title = \"Hello\" %}",
      "category": "Variable",
      "source": "Fluid",
      "isBlock": false
    }
  ]
}
```

The full manifest should be populated from `docs/reference/liquid-filters.md`.

### 2. `Services/ILiquidHelperDictionaryService.cs`

```csharp
using Buzz.OrchardCore.LiquidHelper.Models;

namespace Buzz.OrchardCore.LiquidHelper.Services;

public interface ILiquidHelperDictionaryService
{
    Task<LiquidHelperApiResponse> GetDictionaryAsync();
}
```

### 3. `Services/LiquidHelperDictionaryService.cs`

```csharp
using System.Text.Json;
using Buzz.OrchardCore.LiquidHelper.Models;
using Microsoft.Extensions.FileProviders;
using OrchardCore.ContentManagement.Metadata;
using OrchardCore.ContentManagement.Metadata.Models;
using OrchardCore.Modules;

namespace Buzz.OrchardCore.LiquidHelper.Services;

public sealed class LiquidHelperDictionaryService : ILiquidHelperDictionaryService
{
    private readonly IContentDefinitionManager _contentDefinitionManager;
    private readonly IModuleFileProvider _moduleFileProvider;

    // Cache the static manifest after first load
    private static IReadOnlyList<LiquidFilterInfo>? _cachedFilters;
    private static IReadOnlyList<LiquidTagInfo>? _cachedTags;
    private static readonly object _cacheLock = new();

    // Field type → default property name mapping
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
        IModuleFileProvider moduleFileProvider)
    {
        _contentDefinitionManager = contentDefinitionManager;
        _moduleFileProvider = moduleFileProvider;
    }

    public async Task<LiquidHelperApiResponse> GetDictionaryAsync()
    {
        var (filters, tags) = await LoadStaticManifestAsync();
        var contentFields = await GetContentFieldPathsAsync();

        return new LiquidHelperApiResponse
        {
            Filters = filters,
            Tags = tags,
            ContentFields = contentFields,
        };
    }

    private async Task<(IReadOnlyList<LiquidFilterInfo>, IReadOnlyList<LiquidTagInfo>)>
        LoadStaticManifestAsync()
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

            var fileInfo = _moduleFileProvider.GetFileInfo(
                "wwwroot/liquid-manifest.json");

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
                    var settings = field
                        .GetSettings<LiquidHelperFieldSettings>();

                    if (!settings.IncludeInHelper)
                    {
                        continue;
                    }

                    var fieldTypeName = field.FieldDefinition.Name;

                    if (!FieldPropertyMap.TryGetValue(
                            fieldTypeName, out var properties))
                    {
                        properties = ["Text"]; // fallback
                    }

                    foreach (var prop in properties)
                    {
                        var basePath =
                            $"{part.Name}.{field.Name}.{prop}";

                        result.Add(new ContentTypeFieldPath
                        {
                            ContentType = type.Name,
                            ContentTypeDisplayName = type.DisplayName,
                            PartName = part.Name,
                            PartDisplayName =
                                part.PartDefinition.DisplayName(),
                            FieldName = field.Name,
                            FieldDisplayName =
                                field.DisplayName(),
                            FieldType = fieldTypeName,
                            PropertyName = prop,
                            TemplatePath =
                                $"Model.ContentItem.Content.{basePath}",
                            WorkflowPath =
                                $"ContentItem.Content.{basePath}",
                        });
                    }
                }
            }
        }

        return result.AsReadOnly();
    }

    // Deserialization helper
    private sealed class JsonManifest
    {
        public List<LiquidFilterInfo>? Filters { get; set; }
        public List<LiquidTagInfo>? Tags { get; set; }
    }
}
```

**Key implementation notes**:

1. **IModuleFileProvider** — the OC way to read files from a module's `wwwroot`. The path is relative to the module root.

2. **Static manifest caching** — filters/tags are loaded once per app lifetime (they're static data). Content fields are always queried fresh (they change when content types are edited).

3. **FieldPropertyMap** — maps each OC field type to its Liquid-accessible property names. Some fields have multiple properties (e.g., `LinkField` has both `Url` and `Text`).

4. **Opt-in filtering** — only fields where `IncludeInHelper == true` are included. This uses the settings from Phase 4.

### 4. Startup.cs Addition

```csharp
using Buzz.OrchardCore.LiquidHelper.Services;

// In ConfigureServices:
services.AddScoped<ILiquidHelperDictionaryService,
    LiquidHelperDictionaryService>();
```

## IModuleFileProvider Note

If `IModuleFileProvider` is not available or causes issues, alternatives:
- Use `IWebHostEnvironment.ContentRootFileProvider` with a path like `Areas/Buzz.OrchardCore.LiquidHelper/wwwroot/liquid-manifest.json`
- Embed the JSON as an embedded resource and read via `Assembly.GetManifestResourceStream`
- Use `IOptions<StaticFileOptions>` to locate the file

The simplest fallback is embedding it as a resource in the `.csproj`:
```xml
<ItemGroup>
  <EmbeddedResource Include="wwwroot/liquid-manifest.json" />
</ItemGroup>
```

## Verification

1. Build the project
2. Write a quick integration test or temporary controller action that calls `GetDictionaryAsync()`
3. Confirm filters/tags are loaded from the manifest
4. Enable "Include in Liquid Helper" on a field (Phase 4)
5. Confirm that field appears in the response
6. Disable it — confirm it disappears

## Dependencies on Other Phases
- **Blocks**: Phase 6 (API serves this data)
