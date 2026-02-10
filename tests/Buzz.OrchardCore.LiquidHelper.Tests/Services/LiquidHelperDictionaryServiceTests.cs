using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Buzz.OrchardCore.LiquidHelper.Models;
using Buzz.OrchardCore.LiquidHelper.Services;
using Buzz.OrchardCore.LiquidHelper.Tests.Fixtures;
using Fluid;
using Fluid.Values;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NSubstitute;
using OrchardCore.ContentFields.Fields;
using OrchardCore.ContentManagement;
using OrchardCore.ContentManagement.Metadata;
using OrchardCore.ContentManagement.Metadata.Models;
using OrchardCore.Modules;
using OrchardCore.Settings;
using Xunit;

namespace Buzz.OrchardCore.LiquidHelper.Tests.Services;

public class LiquidHelperDictionaryServiceTests : IDisposable
{
    private readonly IContentDefinitionManager _contentDefinitionManager;
    private readonly TemplateOptions _templateOptions;
    private readonly ContentOptions _contentOptions;
    private readonly ISiteService _siteService;
    private readonly LiquidHelperDictionaryService _sut;

    public LiquidHelperDictionaryServiceTests()
    {
        _contentDefinitionManager = Substitute.For<IContentDefinitionManager>();
        _templateOptions = new TemplateOptions();
        _contentOptions = new ContentOptions();
        _siteService = CreateDefaultSiteService();

        // Register all built-in OrchardCore field types for discovery
        RegisterBuiltInFieldTypes(_contentOptions);

        // Clear and pre-populate the static manifest cache so the service
        // never hits the file system (Application/Module are concrete classes).
        ClearStaticCache();
        SeedStaticCache(
            new Dictionary<string, LiquidFilterInfo>(),
            Array.Empty<LiquidTagInfo>(),
            null);

        var templateOptionsWrapper = Substitute.For<IOptions<TemplateOptions>>();
        templateOptionsWrapper.Value.Returns(_templateOptions);

        var contentOptionsWrapper = Substitute.For<IOptions<ContentOptions>>();
        contentOptionsWrapper.Value.Returns(_contentOptions);

        _sut = new LiquidHelperDictionaryService(
            _contentDefinitionManager,
            Substitute.For<IApplicationContext>(),
            templateOptionsWrapper,
            contentOptionsWrapper,
            Array.Empty<ILiquidHelperItemProvider>(),
            _siteService,
            NullLogger<LiquidHelperDictionaryService>.Instance);
    }

    public void Dispose()
    {
        ClearStaticCache();
    }

    #region Content Field Path Tests

    [Fact]
    public async Task GetDictionaryAsync_TextField_ReturnsTextProperty()
    {
        var type = ContentDefinitionFixture.CreateSimpleType("BlogPost", "Blog Post",
            ContentDefinitionFixture.CreateField("Subtitle", "TextField", includeInHelper: true));

        _contentDefinitionManager.ListTypeDefinitionsAsync()
            .Returns(new[] { type });

        var result = await _sut.GetDictionaryAsync();

        result.ContentFields.Should().ContainSingle()
            .Which.Should().BeEquivalentTo(new
            {
                ContentType = "BlogPost",
                ContentTypeDisplayName = "Blog Post",
                PartName = "BlogPost",
                FieldName = "Subtitle",
                FieldType = "TextField",
                PropertyName = "Text",
                TemplatePath = "Model.ContentItem.Content.BlogPost.Subtitle.Text",
                WorkflowPath = "ContentItem.Content.BlogPost.Subtitle.Text",
            });
    }

    [Fact]
    public async Task GetDictionaryAsync_HtmlField_ReturnsHtmlProperty()
    {
        var type = ContentDefinitionFixture.CreateSimpleType("Page", "Page",
            ContentDefinitionFixture.CreateField("Body", "HtmlField", includeInHelper: true));

        _contentDefinitionManager.ListTypeDefinitionsAsync()
            .Returns(new[] { type });

        var result = await _sut.GetDictionaryAsync();

        result.ContentFields.Should().ContainSingle()
            .Which.PropertyName.Should().Be("Html");
    }

    [Fact]
    public async Task GetDictionaryAsync_LinkField_ReturnsAllProperties()
    {
        var type = ContentDefinitionFixture.CreateSimpleType("Page", "Page",
            ContentDefinitionFixture.CreateField("Website", "LinkField", includeInHelper: true));

        _contentDefinitionManager.ListTypeDefinitionsAsync()
            .Returns(new[] { type });

        var result = await _sut.GetDictionaryAsync();

        // LinkField has Url, Text, and Target properties
        result.ContentFields.Should().HaveCount(3);
        result.ContentFields.Select(f => f.PropertyName)
            .Should().BeEquivalentTo(new[] { "Url", "Text", "Target" });
    }

    [Fact]
    public async Task GetDictionaryAsync_ExcludedField_IsFiltered()
    {
        var type = ContentDefinitionFixture.CreateSimpleType("BlogPost", "Blog Post",
            ContentDefinitionFixture.CreateField("Subtitle", "TextField", includeInHelper: false));

        _contentDefinitionManager.ListTypeDefinitionsAsync()
            .Returns(new[] { type });

        var result = await _sut.GetDictionaryAsync();

        result.ContentFields.Should().BeEmpty();
    }

    [Fact]
    public async Task GetDictionaryAsync_MixedFields_OnlyIncludesOptedIn()
    {
        var type = ContentDefinitionFixture.CreateSimpleType("BlogPost", "Blog Post",
            ContentDefinitionFixture.CreateField("Title", "TextField", includeInHelper: false),
            ContentDefinitionFixture.CreateField("Subtitle", "TextField", includeInHelper: true),
            ContentDefinitionFixture.CreateField("Body", "HtmlField", includeInHelper: true));

        _contentDefinitionManager.ListTypeDefinitionsAsync()
            .Returns(new[] { type });

        var result = await _sut.GetDictionaryAsync();

        result.ContentFields.Should().HaveCount(2);
        result.ContentFields.Select(f => f.FieldName)
            .Should().BeEquivalentTo(new[] { "Subtitle", "Body" });
    }

    [Fact]
    public async Task GetDictionaryAsync_UnregisteredFieldType_DefaultsToTextProperty()
    {
        // A field type that is neither in the known map nor registered in ContentOptions
        var type = ContentDefinitionFixture.CreateSimpleType("Page", "Page",
            ContentDefinitionFixture.CreateField("Custom", "SomeUnregisteredField", includeInHelper: true));

        _contentDefinitionManager.ListTypeDefinitionsAsync()
            .Returns(new[] { type });

        var result = await _sut.GetDictionaryAsync();

        result.ContentFields.Should().ContainSingle()
            .Which.PropertyName.Should().Be("Text");
    }

    [Fact]
    public async Task GetDictionaryAsync_CustomFieldType_DiscoverPropertiesViaReflection()
    {
        // Register a custom field type with ContentOptions using reflection
        // (GetOrAddContentField is internal)
        RegisterCustomField(_contentOptions, typeof(TestCustomField));

        var type = ContentDefinitionFixture.CreateSimpleType("Page", "Page",
            ContentDefinitionFixture.CreateField("MyColor", "TestCustomField", includeInHelper: true));

        _contentDefinitionManager.ListTypeDefinitionsAsync()
            .Returns(new[] { type });

        // Clear the field property map cache to trigger discovery
        ClearStaticCache();
        SeedStaticCache(
            new Dictionary<string, LiquidFilterInfo>(),
            Array.Empty<LiquidTagInfo>(),
            fieldPropertyMap: null);

        var result = await _sut.GetDictionaryAsync();

        // TestCustomField has ColorValue and Opacity properties
        result.ContentFields.Select(f => f.PropertyName)
            .Should().BeEquivalentTo(new[] { "ColorValue", "Opacity" });
    }

    [Fact]
    public async Task GetDictionaryAsync_CustomFieldWithNoProperties_DefaultsToText()
    {
        // Register a custom field type with no declared properties
        RegisterCustomField(_contentOptions, typeof(EmptyCustomField));

        var type = ContentDefinitionFixture.CreateSimpleType("Page", "Page",
            ContentDefinitionFixture.CreateField("Empty", "EmptyCustomField", includeInHelper: true));

        _contentDefinitionManager.ListTypeDefinitionsAsync()
            .Returns(new[] { type });

        ClearStaticCache();
        SeedStaticCache(
            new Dictionary<string, LiquidFilterInfo>(),
            Array.Empty<LiquidTagInfo>(),
            fieldPropertyMap: null);

        var result = await _sut.GetDictionaryAsync();

        result.ContentFields.Should().ContainSingle()
            .Which.PropertyName.Should().Be("Text");
    }

    [Fact]
    public async Task GetDictionaryAsync_NoContentTypes_ReturnsEmptyFields()
    {
        _contentDefinitionManager.ListTypeDefinitionsAsync()
            .Returns(Array.Empty<ContentTypeDefinition>());

        var result = await _sut.GetDictionaryAsync();

        result.ContentFields.Should().BeEmpty();
    }

    #endregion

    #region Field Type Property Mapping Tests

    [Theory]
    [InlineData("TextField", new[] { "Text" })]
    [InlineData("HtmlField", new[] { "Html" })]
    [InlineData("NumericField", new[] { "Value" })]
    [InlineData("BooleanField", new[] { "Value" })]
    [InlineData("DateField", new[] { "Value" })]
    [InlineData("DateTimeField", new[] { "Value" })]
    [InlineData("TimeField", new[] { "Value" })]
    [InlineData("MultiTextField", new[] { "Values" })]
    public async Task GetDictionaryAsync_FieldType_MapsToExpectedProperties(
        string fieldType,
        string[] expectedProperties)
    {
        var type = ContentDefinitionFixture.CreateSimpleType("Test", "Test",
            ContentDefinitionFixture.CreateField("MyField", fieldType, includeInHelper: true));

        _contentDefinitionManager.ListTypeDefinitionsAsync()
            .Returns(new[] { type });

        var result = await _sut.GetDictionaryAsync();

        result.ContentFields.Select(f => f.PropertyName)
            .Should().BeEquivalentTo(expectedProperties);
    }

    [Fact]
    public async Task GetDictionaryAsync_LinkField_ReturnsMultipleProperties()
    {
        var type = ContentDefinitionFixture.CreateSimpleType("Test", "Test",
            ContentDefinitionFixture.CreateField("MyLink", "LinkField", includeInHelper: true));

        _contentDefinitionManager.ListTypeDefinitionsAsync()
            .Returns(new[] { type });

        var result = await _sut.GetDictionaryAsync();

        // LinkField has Url, Text, and Target properties
        result.ContentFields.Select(f => f.PropertyName)
            .Should().Contain("Url")
            .And.Contain("Text");
    }

    [Fact]
    public async Task GetDictionaryAsync_ContentPickerField_ReturnsContentItemIds()
    {
        var type = ContentDefinitionFixture.CreateSimpleType("Test", "Test",
            ContentDefinitionFixture.CreateField("Related", "ContentPickerField", includeInHelper: true));

        _contentDefinitionManager.ListTypeDefinitionsAsync()
            .Returns(new[] { type });

        var result = await _sut.GetDictionaryAsync();

        result.ContentFields.Select(f => f.PropertyName)
            .Should().Contain("ContentItemIds");
    }

    [Fact]
    public async Task GetDictionaryAsync_UserPickerField_ReturnsUserIds()
    {
        var type = ContentDefinitionFixture.CreateSimpleType("Test", "Test",
            ContentDefinitionFixture.CreateField("Author", "UserPickerField", includeInHelper: true));

        _contentDefinitionManager.ListTypeDefinitionsAsync()
            .Returns(new[] { type });

        var result = await _sut.GetDictionaryAsync();

        result.ContentFields.Select(f => f.PropertyName)
            .Should().Contain("UserIds");
    }

    #endregion

    #region Expression Path Tests

    [Fact]
    public async Task GetDictionaryAsync_TemplatePath_HasModelPrefix()
    {
        var type = ContentDefinitionFixture.CreateSimpleType("Article", "Article",
            ContentDefinitionFixture.CreateField("Summary", "TextField", includeInHelper: true));

        _contentDefinitionManager.ListTypeDefinitionsAsync()
            .Returns(new[] { type });

        var result = await _sut.GetDictionaryAsync();

        result.ContentFields.Should().ContainSingle()
            .Which.TemplatePath.Should().Be("Model.ContentItem.Content.Article.Summary.Text");
    }

    [Fact]
    public async Task GetDictionaryAsync_WorkflowPath_HasNoModelPrefix()
    {
        var type = ContentDefinitionFixture.CreateSimpleType("Article", "Article",
            ContentDefinitionFixture.CreateField("Summary", "TextField", includeInHelper: true));

        _contentDefinitionManager.ListTypeDefinitionsAsync()
            .Returns(new[] { type });

        var result = await _sut.GetDictionaryAsync();

        result.ContentFields.Should().ContainSingle()
            .Which.WorkflowPath.Should().Be("ContentItem.Content.Article.Summary.Text");
    }

    #endregion

    #region API Response Shape Tests

    [Fact]
    public async Task GetDictionaryAsync_ReturnsAllCollections()
    {
        _contentDefinitionManager.ListTypeDefinitionsAsync()
            .Returns(Array.Empty<ContentTypeDefinition>());

        var result = await _sut.GetDictionaryAsync();

        result.Should().NotBeNull();
        result.Filters.Should().NotBeNull();
        result.Tags.Should().NotBeNull();
        result.ContentFields.Should().NotBeNull();
        result.ExtensionItems.Should().NotBeNull();
        result.ExtensionCategories.Should().NotBeNull();
    }

    [Fact]
    public async Task GetDictionaryAsync_ResponseSerializesToExpectedShape()
    {
        var type = ContentDefinitionFixture.CreateSimpleType("Blog", "Blog",
            ContentDefinitionFixture.CreateField("Title", "TextField", includeInHelper: true));

        _contentDefinitionManager.ListTypeDefinitionsAsync()
            .Returns(new[] { type });

        var result = await _sut.GetDictionaryAsync();
        var json = JsonSerializer.Serialize(result, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        });

        var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        root.TryGetProperty("filters", out _).Should().BeTrue();
        root.TryGetProperty("tags", out _).Should().BeTrue();
        root.TryGetProperty("contentFields", out _).Should().BeTrue();
        root.TryGetProperty("extensionItems", out _).Should().BeTrue();
        root.TryGetProperty("extensionCategories", out _).Should().BeTrue();

        var fields = root.GetProperty("contentFields");
        fields.GetArrayLength().Should().Be(1);

        var field = fields[0];
        field.GetProperty("contentType").GetString().Should().Be("Blog");
        field.GetProperty("templatePath").GetString()
            .Should().Be("Model.ContentItem.Content.Blog.Title.Text");
        field.GetProperty("workflowPath").GetString()
            .Should().Be("ContentItem.Content.Blog.Title.Text");
    }

    #endregion

    #region LiquidHelperFieldSettings Round-Trip Tests

    [Fact]
    public void LiquidHelperFieldSettings_DefaultsToFalse()
    {
        var settings = new LiquidHelperFieldSettings();
        settings.IncludeInHelper.Should().BeFalse();
    }

    [Fact]
    public void LiquidHelperFieldSettings_SerializationRoundTrip()
    {
        var original = new LiquidHelperFieldSettings { IncludeInHelper = true };
        var json = JsonSerializer.Serialize(original);
        var deserialized = JsonSerializer.Deserialize<LiquidHelperFieldSettings>(json);

        deserialized.Should().NotBeNull();
        deserialized!.IncludeInHelper.Should().BeTrue();
    }

    [Fact]
    public void LiquidHelperFieldSettings_DeserializesFromContentDefinitionJson()
    {
        var settingsJson = new JsonObject
        {
            ["LiquidHelperFieldSettings"] = new JsonObject
            {
                ["IncludeInHelper"] = true,
            },
        };

        var field = new ContentPartFieldDefinition(
            new ContentFieldDefinition("TextField"),
            "TestField",
            settingsJson);

        var settings = field.GetSettings<LiquidHelperFieldSettings>();
        settings.IncludeInHelper.Should().BeTrue();
    }

    [Fact]
    public void LiquidHelperFieldSettings_MissingSettings_DefaultsToFalse()
    {
        var field = new ContentPartFieldDefinition(
            new ContentFieldDefinition("TextField"),
            "TestField",
            new JsonObject());

        var settings = field.GetSettings<LiquidHelperFieldSettings>();
        settings.IncludeInHelper.Should().BeFalse();
    }

    #endregion

    #region Runtime Filter Discovery Tests

    [Fact]
    public async Task GetDictionaryAsync_RuntimeFilter_WithMetadata_UsesManifestInfo()
    {
        var metadata = new Dictionary<string, LiquidFilterInfo>
        {
            ["slugify"] = new LiquidFilterInfo
            {
                Name = "slugify",
                Description = "Converts to URL slug.",
                Syntax = "{{ value | slugify }}",
                Example = "{{ \"Hello World\" | slugify }} → hello-world",
                Category = "String",
                Source = "Fluid",
            },
        };

        ClearStaticCache();
        SeedStaticCache(metadata, Array.Empty<LiquidTagInfo>(), null);

        // Register the filter in TemplateOptions
        _templateOptions.Filters.AddFilter("slugify", (input, args, ctx) =>
            new ValueTask<FluidValue>(input));

        _contentDefinitionManager.ListTypeDefinitionsAsync()
            .Returns(Array.Empty<ContentTypeDefinition>());

        var result = await _sut.GetDictionaryAsync();

        var slugify = result.Filters.Should().Contain(f => f.Name == "slugify")
            .Which;

        slugify.Should().BeEquivalentTo(new
        {
            Name = "slugify",
            Description = "Converts to URL slug.",
            Category = "String",
            Source = "Fluid",
        });
    }

    [Fact]
    public async Task GetDictionaryAsync_RuntimeFilter_WithoutMetadata_CreatesUndocumented()
    {
        ClearStaticCache();
        SeedStaticCache(
            new Dictionary<string, LiquidFilterInfo>(),
            Array.Empty<LiquidTagInfo>(),
            null);

        // Register a filter that has no manifest entry
        _templateOptions.Filters.AddFilter("my_custom_filter", (input, args, ctx) =>
            new ValueTask<FluidValue>(input));

        _contentDefinitionManager.ListTypeDefinitionsAsync()
            .Returns(Array.Empty<ContentTypeDefinition>());

        var result = await _sut.GetDictionaryAsync();

        // TemplateOptions comes pre-loaded with Fluid built-in filters,
        // so we check that our custom filter appears with the expected shape
        var custom = result.Filters.Should().Contain(f => f.Name == "my_custom_filter")
            .Which;

        custom.Should().BeEquivalentTo(new
        {
            Name = "my_custom_filter",
            Description = string.Empty,
            Syntax = "{{ value | my_custom_filter }}",
            Example = string.Empty,
            Category = "Other",
            Source = "Unknown",
        });
    }

    [Fact]
    public async Task GetDictionaryAsync_MixedFilters_DocumentedAndUndocumented()
    {
        var metadata = new Dictionary<string, LiquidFilterInfo>
        {
            ["slugify"] = new LiquidFilterInfo
            {
                Name = "slugify",
                Description = "Converts to URL slug.",
                Syntax = "{{ value | slugify }}",
                Category = "String",
                Source = "Fluid",
            },
        };

        ClearStaticCache();
        SeedStaticCache(metadata, Array.Empty<LiquidTagInfo>(), null);

        _templateOptions.Filters.AddFilter("slugify", (input, args, ctx) =>
            new ValueTask<FluidValue>(input));
        _templateOptions.Filters.AddFilter("unknown_one", (input, args, ctx) =>
            new ValueTask<FluidValue>(input));

        _contentDefinitionManager.ListTypeDefinitionsAsync()
            .Returns(Array.Empty<ContentTypeDefinition>());

        var result = await _sut.GetDictionaryAsync();

        result.Filters.Should().Contain(f => f.Name == "slugify" && f.Source == "Fluid");
        result.Filters.Should().Contain(f => f.Name == "unknown_one" && f.Source == "Unknown");
    }

    [Fact]
    public async Task GetDictionaryAsync_BuiltInFiltersWithNoMetadata_AllMarkedUndocumented()
    {
        ClearStaticCache();
        SeedStaticCache(
            new Dictionary<string, LiquidFilterInfo>(),
            Array.Empty<LiquidTagInfo>(),
            null);

        // Don't register any extra filters — TemplateOptions has Fluid built-ins

        _contentDefinitionManager.ListTypeDefinitionsAsync()
            .Returns(Array.Empty<ContentTypeDefinition>());

        var result = await _sut.GetDictionaryAsync();

        // Fluid built-in filters are present and all marked as undocumented
        result.Filters.Should().NotBeEmpty();
        result.Filters.Should().OnlyContain(f => f.Source == "Unknown" && f.Category == "Other");
    }

    [Fact]
    public async Task GetDictionaryAsync_ManifestMetadataNotInRuntime_IsNotIncluded()
    {
        var metadata = new Dictionary<string, LiquidFilterInfo>
        {
            ["orphan_filter"] = new LiquidFilterInfo
            {
                Name = "orphan_filter",
                Description = "This filter is in the manifest but not registered at runtime.",
                Syntax = "{{ value | orphan_filter }}",
                Category = "String",
                Source = "Fluid",
            },
        };

        ClearStaticCache();
        SeedStaticCache(metadata, Array.Empty<LiquidTagInfo>(), null);

        // Don't register orphan_filter in TemplateOptions

        _contentDefinitionManager.ListTypeDefinitionsAsync()
            .Returns(Array.Empty<ContentTypeDefinition>());

        var result = await _sut.GetDictionaryAsync();

        // orphan_filter is in the manifest but not registered at runtime,
        // so it should not appear in results
        result.Filters.Should().NotContain(f => f.Name == "orphan_filter");
    }

    #endregion

    #region Extension Provider Tests

    [Fact]
    public async Task GetDictionaryAsync_WithProviders_ReturnsExtensionItems()
    {
        var provider = new TestLiquidHelperProvider(
            "Test Category",
            parentCategory: null,
            order: 10,
            new List<LiquidHelperItem>
            {
                new()
                {
                    Name = "TestItem",
                    DisplayName = "Test Item",
                    Description = "A test item",
                    Syntax = "{{ test }}",
                    Category = "Test Category",
                    Subcategory = "Group A",
                    Badge = "Info",
                },
            });

        var sut = CreateServiceWithProviders(provider);

        _contentDefinitionManager.ListTypeDefinitionsAsync()
            .Returns(Array.Empty<ContentTypeDefinition>());

        var result = await sut.GetDictionaryAsync();

        result.ExtensionItems.Should().ContainSingle()
            .Which.Should().BeEquivalentTo(new
            {
                Name = "TestItem",
                DisplayName = "Test Item",
                Category = "Test Category",
                Subcategory = "Group A",
            });

        result.ExtensionCategories.Should().ContainSingle()
            .Which.Should().BeEquivalentTo(new
            {
                Name = "Test Category",
                ParentCategory = (string?)null,
                Order = 10,
                ItemCount = 1,
            });
    }

    [Fact]
    public async Task GetDictionaryAsync_MultipleProviders_AggregatesItems()
    {
        var provider1 = new TestLiquidHelperProvider(
            "Category A", null, 10,
            new List<LiquidHelperItem>
            {
                new() { Name = "Item1", Category = "Category A" },
            });

        var provider2 = new TestLiquidHelperProvider(
            "Category B", null, 20,
            new List<LiquidHelperItem>
            {
                new() { Name = "Item2", Category = "Category B" },
                new() { Name = "Item3", Category = "Category B" },
            });

        var sut = CreateServiceWithProviders(provider1, provider2);

        _contentDefinitionManager.ListTypeDefinitionsAsync()
            .Returns(Array.Empty<ContentTypeDefinition>());

        var result = await sut.GetDictionaryAsync();

        result.ExtensionItems.Should().HaveCount(3);
        result.ExtensionCategories.Should().HaveCount(2);
        result.ExtensionCategories.Should().BeInAscendingOrder(c => c.Order);
    }

    [Fact]
    public async Task GetDictionaryAsync_ProviderWithParentCategory_TracksHierarchy()
    {
        var provider = new TestLiquidHelperProvider(
            "Forms", "Content", 100,
            new List<LiquidHelperItem>
            {
                new() { Name = "FormField", Category = "Forms" },
            });

        var sut = CreateServiceWithProviders(provider);

        _contentDefinitionManager.ListTypeDefinitionsAsync()
            .Returns(Array.Empty<ContentTypeDefinition>());

        var result = await sut.GetDictionaryAsync();

        result.ExtensionCategories.Should().ContainSingle()
            .Which.ParentCategory.Should().Be("Content");
    }

    [Fact]
    public async Task GetDictionaryAsync_NoProviders_ReturnsEmptyExtensions()
    {
        _contentDefinitionManager.ListTypeDefinitionsAsync()
            .Returns(Array.Empty<ContentTypeDefinition>());

        var result = await _sut.GetDictionaryAsync();

        result.ExtensionItems.Should().BeEmpty();
        result.ExtensionCategories.Should().BeEmpty();
    }

    [Fact]
    public async Task GetDictionaryAsync_ScopedProvider_IncludedWhenScopeMatches()
    {
        var provider = new ScopedTestLiquidHelperProvider(
            "Forms", null, 10,
            new List<LiquidHelperItem>
            {
                new() { Name = "FormItem", Category = "Forms" },
            },
            scopes: new[] { "Workflow", "WorkflowType" });

        var sut = CreateServiceWithProviders(provider);

        _contentDefinitionManager.ListTypeDefinitionsAsync()
            .Returns(Array.Empty<ContentTypeDefinition>());

        var result = await sut.GetDictionaryAsync("Workflow");

        result.ExtensionItems.Should().ContainSingle()
            .Which.Name.Should().Be("FormItem");
    }

    [Fact]
    public async Task GetDictionaryAsync_ScopedProvider_ExcludedWhenScopeDoesNotMatch()
    {
        var provider = new ScopedTestLiquidHelperProvider(
            "Forms", null, 10,
            new List<LiquidHelperItem>
            {
                new() { Name = "FormItem", Category = "Forms" },
            },
            scopes: new[] { "Workflow", "WorkflowType" });

        var sut = CreateServiceWithProviders(provider);

        _contentDefinitionManager.ListTypeDefinitionsAsync()
            .Returns(Array.Empty<ContentTypeDefinition>());

        var result = await sut.GetDictionaryAsync("ContentTypes");

        result.ExtensionItems.Should().BeEmpty();
        result.ExtensionCategories.Should().BeEmpty();
    }

    [Fact]
    public async Task GetDictionaryAsync_GlobalProvider_IncludedRegardlessOfScope()
    {
        var globalProvider = new TestLiquidHelperProvider(
            "Global", null, 10,
            new List<LiquidHelperItem>
            {
                new() { Name = "GlobalItem", Category = "Global" },
            });

        var scopedProvider = new ScopedTestLiquidHelperProvider(
            "Scoped", null, 20,
            new List<LiquidHelperItem>
            {
                new() { Name = "ScopedItem", Category = "Scoped" },
            },
            scopes: new[] { "Workflow" });

        var sut = CreateServiceWithProviders(globalProvider, scopedProvider);

        _contentDefinitionManager.ListTypeDefinitionsAsync()
            .Returns(Array.Empty<ContentTypeDefinition>());

        // When on ContentTypes, only global provider should be included
        var result = await sut.GetDictionaryAsync("ContentTypes");

        result.ExtensionItems.Should().ContainSingle()
            .Which.Name.Should().Be("GlobalItem");
    }

    [Fact]
    public async Task GetDictionaryAsync_NoScopeProvided_IncludesAllProviders()
    {
        var globalProvider = new TestLiquidHelperProvider(
            "Global", null, 10,
            new List<LiquidHelperItem>
            {
                new() { Name = "GlobalItem", Category = "Global" },
            });

        var scopedProvider = new ScopedTestLiquidHelperProvider(
            "Scoped", null, 20,
            new List<LiquidHelperItem>
            {
                new() { Name = "ScopedItem", Category = "Scoped" },
            },
            scopes: new[] { "Workflow" });

        var sut = CreateServiceWithProviders(globalProvider, scopedProvider);

        _contentDefinitionManager.ListTypeDefinitionsAsync()
            .Returns(Array.Empty<ContentTypeDefinition>());

        // When no scope provided, all providers are included
        var result = await sut.GetDictionaryAsync();

        result.ExtensionItems.Should().HaveCount(2);
        result.ExtensionItems.Select(i => i.Name).Should().Contain(new[] { "GlobalItem", "ScopedItem" });
    }

    [Fact]
    public async Task GetDictionaryAsync_ScopeMatching_IsCaseInsensitive()
    {
        var provider = new ScopedTestLiquidHelperProvider(
            "Forms", null, 10,
            new List<LiquidHelperItem>
            {
                new() { Name = "FormItem", Category = "Forms" },
            },
            scopes: new[] { "Workflow" });

        var sut = CreateServiceWithProviders(provider);

        _contentDefinitionManager.ListTypeDefinitionsAsync()
            .Returns(Array.Empty<ContentTypeDefinition>());

        // Scope matching should be case-insensitive
        var result = await sut.GetDictionaryAsync("workflow");

        result.ExtensionItems.Should().ContainSingle()
            .Which.Name.Should().Be("FormItem");
    }

    private LiquidHelperDictionaryService CreateServiceWithProviders(
        params ILiquidHelperItemProvider[] providers)
    {
        var templateOptionsWrapper = Substitute.For<IOptions<TemplateOptions>>();
        templateOptionsWrapper.Value.Returns(_templateOptions);

        var contentOptionsWrapper = Substitute.For<IOptions<ContentOptions>>();
        contentOptionsWrapper.Value.Returns(_contentOptions);

        return new LiquidHelperDictionaryService(
            _contentDefinitionManager,
            Substitute.For<IApplicationContext>(),
            templateOptionsWrapper,
            contentOptionsWrapper,
            providers,
            _siteService,
            NullLogger<LiquidHelperDictionaryService>.Instance);
    }

    #endregion

    #region Helpers

    private static void SeedStaticCache(
        Dictionary<string, LiquidFilterInfo>? filterMetadata,
        IReadOnlyList<LiquidTagInfo>? tags,
        Dictionary<string, string[]>? fieldPropertyMap)
    {
        var type = typeof(LiquidHelperDictionaryService);
        const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Static;

        type.GetField("_cachedFilterMetadata", flags)!.SetValue(null, filterMetadata);
        type.GetField("_cachedTags", flags)!.SetValue(null, tags);
        type.GetField("_cachedFieldPropertyMap", flags)!.SetValue(null, fieldPropertyMap);
    }

    private static void ClearStaticCache()
    {
        var type = typeof(LiquidHelperDictionaryService);
        const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Static;

        type.GetField("_cachedFilterMetadata", flags)?.SetValue(null, null);
        type.GetField("_cachedTags", flags)?.SetValue(null, null);
        type.GetField("_cachedFieldPropertyMap", flags)?.SetValue(null, null);
    }

    /// <summary>
    /// Registers a custom field type in ContentOptions using reflection
    /// (GetOrAddContentField is internal).
    /// </summary>
    private static void RegisterCustomField(ContentOptions contentOptions, Type fieldType)
    {
        var method = typeof(ContentOptions).GetMethod(
            "GetOrAddContentField",
            BindingFlags.NonPublic | BindingFlags.Instance);

        method!.Invoke(contentOptions, new object[] { fieldType });
    }

    /// <summary>
    /// Registers all built-in OrchardCore field types for testing.
    /// </summary>
    private static ISiteService CreateDefaultSiteService()
    {
        // ISite declares its own As<T>() instance method.
        // NSubstitute returns null for unmocked generic methods,
        // so we must explicitly configure it to return default settings.
        var site = Substitute.For<ISite>();
        site.As<LiquidHelperSettings>().Returns(new LiquidHelperSettings());

        var siteService = Substitute.For<ISiteService>();
        siteService.GetSiteSettingsAsync().Returns(site);

        return siteService;
    }

    private static void RegisterBuiltInFieldTypes(ContentOptions contentOptions)
    {
        RegisterCustomField(contentOptions, typeof(TextField));
        RegisterCustomField(contentOptions, typeof(HtmlField));
        RegisterCustomField(contentOptions, typeof(NumericField));
        RegisterCustomField(contentOptions, typeof(BooleanField));
        RegisterCustomField(contentOptions, typeof(DateField));
        RegisterCustomField(contentOptions, typeof(DateTimeField));
        RegisterCustomField(contentOptions, typeof(TimeField));
        RegisterCustomField(contentOptions, typeof(LinkField));
        RegisterCustomField(contentOptions, typeof(ContentPickerField));
        RegisterCustomField(contentOptions, typeof(MultiTextField));
        RegisterCustomField(contentOptions, typeof(UserPickerField));
    }

    #endregion
}

#region Test Custom Field Types

/// <summary>
/// A test custom content field with multiple properties to verify reflection-based discovery.
/// </summary>
public class TestCustomField : ContentField
{
    public string? ColorValue { get; set; }
    public decimal Opacity { get; set; }
}

/// <summary>
/// A test custom content field with no declared properties to verify fallback behavior.
/// </summary>
public class EmptyCustomField : ContentField
{
}

#endregion

#region Test Liquid Helper Provider

/// <summary>
/// A test implementation of ILiquidHelperItemProvider for unit testing.
/// Uses default Scopes (empty = global).
/// </summary>
public class TestLiquidHelperProvider : ILiquidHelperItemProvider
{
    private readonly string _category;
    private readonly string? _parentCategory;
    private readonly int _order;
    private readonly IReadOnlyList<LiquidHelperItem> _items;

    public TestLiquidHelperProvider(
        string category,
        string? parentCategory,
        int order,
        IReadOnlyList<LiquidHelperItem> items)
    {
        _category = category;
        _parentCategory = parentCategory;
        _order = order;
        _items = items;
    }

    public string Category => _category;
    public string ParentCategory => _parentCategory!;
    public int Order => _order;

    public Task<IReadOnlyList<LiquidHelperItem>> GetItemsAsync()
        => Task.FromResult(_items);
}

/// <summary>
/// A test implementation of ILiquidHelperItemProvider with configurable scopes.
/// </summary>
public class ScopedTestLiquidHelperProvider : ILiquidHelperItemProvider
{
    private readonly string _category;
    private readonly string? _parentCategory;
    private readonly int _order;
    private readonly IReadOnlyList<LiquidHelperItem> _items;
    private readonly IReadOnlyList<string> _scopes;

    public ScopedTestLiquidHelperProvider(
        string category,
        string? parentCategory,
        int order,
        IReadOnlyList<LiquidHelperItem> items,
        IReadOnlyList<string> scopes)
    {
        _category = category;
        _parentCategory = parentCategory;
        _order = order;
        _items = items;
        _scopes = scopes;
    }

    public string Category => _category;
    public string ParentCategory => _parentCategory!;
    public int Order => _order;
    public IReadOnlyList<string> Scopes => _scopes;

    public Task<IReadOnlyList<LiquidHelperItem>> GetItemsAsync()
        => Task.FromResult(_items);
}

#endregion
