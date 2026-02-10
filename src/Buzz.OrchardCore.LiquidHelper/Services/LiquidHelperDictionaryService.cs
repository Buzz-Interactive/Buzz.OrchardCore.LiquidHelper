using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using System.Threading.Tasks;
using Buzz.OrchardCore.LiquidHelper.Models;
using Fluid;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OrchardCore.ContentManagement;
using OrchardCore.ContentManagement.Metadata;
using OrchardCore.ContentManagement.Metadata.Models;
using OrchardCore.Entities;
using OrchardCore.Modules;
using OrchardCore.Settings;

namespace Buzz.OrchardCore.LiquidHelper.Services;

public sealed class LiquidHelperDictionaryService : ILiquidHelperDictionaryService
{
    private readonly IContentDefinitionManager _contentDefinitionManager;
    private readonly IApplicationContext _applicationContext;
    private readonly TemplateOptions _templateOptions;
    private readonly ContentOptions _contentOptions;
    private readonly IEnumerable<ILiquidHelperItemProvider> _itemProviders;
    private readonly ISiteService _siteService;
    private readonly ILogger<LiquidHelperDictionaryService> _logger;

    private static Dictionary<string, LiquidFilterInfo> _cachedFilterMetadata;
    private static IReadOnlyList<LiquidTagInfo> _cachedTags;
    private static Dictionary<string, string[]> _cachedFieldPropertyMap;
    private static Dictionary<string, string[]> _cachedPartPropertyMap;
    private static readonly object _cacheLock = new();

    /// <summary>
    /// Property names to exclude when discovering field properties via reflection.
    /// These are inherited from ContentField or ContentElement base classes.
    /// </summary>
    private static readonly HashSet<string> ExcludedPropertyNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "ContentItem",
    };

    public LiquidHelperDictionaryService(
        IContentDefinitionManager contentDefinitionManager,
        IApplicationContext applicationContext,
        IOptions<TemplateOptions> templateOptions,
        IOptions<ContentOptions> contentOptions,
        IEnumerable<ILiquidHelperItemProvider> itemProviders,
        ISiteService siteService,
        ILogger<LiquidHelperDictionaryService> logger)
    {
        _contentDefinitionManager = contentDefinitionManager;
        _applicationContext = applicationContext;
        _templateOptions = templateOptions.Value;
        _contentOptions = contentOptions.Value;
        _itemProviders = itemProviders;
        _siteService = siteService;
        _logger = logger;
    }

    public async Task<LiquidHelperApiResponse> GetDictionaryAsync(string scope = null)
    {
        var site = await _siteService.GetSiteSettingsAsync();
        var settings = site.As<LiquidHelperSettings>();

        var visibility = new LiquidHelperVisibility
        {
            ShowFilters = settings.ShowFilters,
            ShowTags = settings.ShowTags,
            ShowContentFields = settings.ShowContentFields,
            ShowExtensions = settings.ShowExtensions,
            ShowUndocumented = settings.ShowUndocumented,
        };

        var response = new LiquidHelperApiResponse
        {
            Visibility = visibility,
        };

        if (settings.ShowFilters || settings.ShowUndocumented)
        {
            response.Filters = GetRegisteredFilters();
        }

        if (settings.ShowTags)
        {
            response.Tags = LoadTags();
        }

        if (settings.ShowContentFields)
        {
            response.ContentFields = await GetContentFieldPathsAsync();
        }

        if (settings.ShowExtensions)
        {
            var (extensionItems, extensionCategories) = await GetExtensionItemsAsync(scope);
            response.ExtensionItems = extensionItems;
            response.ExtensionCategories = extensionCategories;
        }

        return response;
    }

    private IReadOnlyList<LiquidFilterInfo> GetRegisteredFilters()
    {
        var metadata = LoadFilterMetadata();
        var result = new List<LiquidFilterInfo>();

        foreach (var kvp in _templateOptions.Filters)
        {
            if (metadata.TryGetValue(kvp.Key, out var info))
            {
                result.Add(info);
            }
            else
            {
                result.Add(new LiquidFilterInfo
                {
                    Name = kvp.Key,
                    Description = string.Empty,
                    Syntax = "{{ value | " + kvp.Key + " }}",
                    Example = string.Empty,
                    Category = "Other",
                    Source = "Unknown",
                });
            }
        }

        return result.AsReadOnly();
    }

    private Dictionary<string, LiquidFilterInfo> LoadFilterMetadata()
    {
        if (_cachedFilterMetadata is not null)
        {
            return _cachedFilterMetadata;
        }

        lock (_cacheLock)
        {
            if (_cachedFilterMetadata is not null)
            {
                return _cachedFilterMetadata;
            }

            var manifest = LoadManifestFromFile();
            var filters = manifest?.Filters ?? [];

            _cachedFilterMetadata = filters.ToDictionary(f => f.Name, f => f);
            _cachedTags = manifest?.Tags?.AsReadOnly()
                ?? (IReadOnlyList<LiquidTagInfo>)[];

            return _cachedFilterMetadata;
        }
    }

    private IReadOnlyList<LiquidTagInfo> LoadTags()
    {
        if (_cachedTags is not null)
        {
            return _cachedTags;
        }

        // Loading filter metadata also populates _cachedTags
        LoadFilterMetadata();

        return _cachedTags;
    }

    private JsonManifest LoadManifestFromFile()
    {
        var module = _applicationContext.Application
            .GetModule("Buzz.OrchardCore.LiquidHelper");
        var fileInfo = module.GetFileInfo("wwwroot/liquid-manifest.json");

        using var stream = fileInfo.CreateReadStream();
        return JsonSerializer.Deserialize<JsonManifest>(stream,
            new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true,
            });
    }

    private async Task<IReadOnlyList<ContentTypeFieldPath>> GetContentFieldPathsAsync()
    {
        var result = new List<ContentTypeFieldPath>();
        var types = await _contentDefinitionManager.ListTypeDefinitionsAsync();
        var fieldPropertyMap = GetFieldPropertyMap();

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

                    if (!fieldPropertyMap.TryGetValue(fieldTypeName, out var properties))
                    {
                        // Fallback for fields not in the map (shouldn't happen with dynamic discovery,
                        // but provides a safe default for edge cases)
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

    /// <summary>
    /// Builds a map of field type names to their accessible property names
    /// by reflecting over all registered content field types.
    /// </summary>
    public Dictionary<string, string[]> GetFieldPropertyMap()
    {
        if (_cachedFieldPropertyMap is not null)
        {
            return _cachedFieldPropertyMap;
        }

        lock (_cacheLock)
        {
            if (_cachedFieldPropertyMap is not null)
            {
                return _cachedFieldPropertyMap;
            }

            var map = new Dictionary<string, string[]>();

            foreach (var fieldOption in _contentOptions.ContentFieldOptions)
            {
                var fieldTypeName = fieldOption.Type.Name;
                var properties = DiscoverFieldProperties(fieldOption.Type);
                map[fieldTypeName] = properties;
            }

            _cachedFieldPropertyMap = map;
            return _cachedFieldPropertyMap;
        }
    }

    /// <summary>
    /// Builds a map of part type names to their accessible property names
    /// by reflecting over all registered content part types.
    /// </summary>
    public Dictionary<string, string[]> GetPartPropertyMap()
    {
        if (_cachedPartPropertyMap is not null)
        {
            return _cachedPartPropertyMap;
        }

        lock (_cacheLock)
        {
            if (_cachedPartPropertyMap is not null)
            {
                return _cachedPartPropertyMap;
            }

            var map = new Dictionary<string, string[]>();

            foreach (var partOption in _contentOptions.ContentPartOptions)
            {
                var partTypeName = partOption.Type.Name;
                var properties = DiscoverFieldProperties(partOption.Type);
                map[partTypeName] = properties;
            }

            _cachedPartPropertyMap = map;
            return _cachedPartPropertyMap;
        }
    }

    /// <summary>
    /// Uses reflection to discover public instance properties on a ContentField type
    /// that are likely to be useful in Liquid templates.
    /// </summary>
    private static string[] DiscoverFieldProperties(Type fieldType)
    {
        var properties = fieldType
            .GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(p => p.CanRead && !ExcludedPropertyNames.Contains(p.Name))
            .Select(p => p.Name)
            .ToArray();

        // If no properties found on the declared type, fall back to "Text"
        return properties.Length > 0 ? properties : ["Text"];
    }

    /// <summary>
    /// Collects items from all registered ILiquidHelperItemProvider implementations,
    /// filtering by scope if provided.
    /// </summary>
    /// <param name="scope">The current controller name for filtering. Null or empty includes all providers.</param>
    private async Task<(IReadOnlyList<LiquidHelperItem>, IReadOnlyList<ExtensionCategory>)> GetExtensionItemsAsync(string scope)
    {
        var allItems = new List<LiquidHelperItem>();
        var categoryMap = new Dictionary<string, ExtensionCategory>();

        foreach (var provider in _itemProviders.OrderBy(p => p.Order))
        {
            // Filter by scope: include if provider has no scopes (global) or scope matches any of them
            if (!ProviderMatchesScope(provider, scope))
            {
                continue;
            }

            try
            {
                var items = await provider.GetItemsAsync();
                allItems.AddRange(items);

                // Track category info from this provider
                if (!categoryMap.ContainsKey(provider.Category))
                {
                    categoryMap[provider.Category] = new ExtensionCategory
                    {
                        Name = provider.Category,
                        ParentCategory = provider.ParentCategory,
                        Order = provider.Order,
                        ItemCount = 0,
                    };
                }

                categoryMap[provider.Category].ItemCount += items.Count;
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error getting items from provider {ProviderType} for category {Category}",
                    provider.GetType().FullName,
                    provider.Category);
            }
        }

        var categories = categoryMap.Values
            .OrderBy(c => c.Order)
            .ThenBy(c => c.Name)
            .ToList()
            .AsReadOnly();

        return (allItems.AsReadOnly(), categories);
    }

    /// <summary>
    /// Checks if a provider should be included based on the current scope.
    /// </summary>
    /// <param name="provider">The provider to check.</param>
    /// <param name="scope">The current controller name.</param>
    /// <returns>True if the provider should be included.</returns>
    private static bool ProviderMatchesScope(ILiquidHelperItemProvider provider, string scope)
    {
        var scopes = provider.Scopes;

        // No scopes defined = global, show everywhere
        if (scopes is null || scopes.Count == 0)
        {
            return true;
        }

        // No scope provided in request = show all providers
        if (string.IsNullOrEmpty(scope))
        {
            return true;
        }

        // Check if scope matches any of the provider's scopes (case-insensitive)
        return scopes.Any(s => scope.Equals(s, StringComparison.OrdinalIgnoreCase));
    }

    private sealed class JsonManifest
    {
        public List<LiquidFilterInfo> Filters { get; set; }
        public List<LiquidTagInfo> Tags { get; set; }
    }
}
