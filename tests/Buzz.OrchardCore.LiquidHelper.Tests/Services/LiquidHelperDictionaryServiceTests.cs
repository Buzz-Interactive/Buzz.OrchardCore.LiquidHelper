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
using FluentAssertions;
using NSubstitute;
using OrchardCore.ContentManagement.Metadata;
using OrchardCore.ContentManagement.Metadata.Models;
using OrchardCore.Modules;
using Xunit;

namespace Buzz.OrchardCore.LiquidHelper.Tests.Services;

public class LiquidHelperDictionaryServiceTests : IDisposable
{
    private readonly IContentDefinitionManager _contentDefinitionManager;
    private readonly LiquidHelperDictionaryService _sut;

    public LiquidHelperDictionaryServiceTests()
    {
        _contentDefinitionManager = Substitute.For<IContentDefinitionManager>();

        // Clear and pre-populate the static manifest cache so the service
        // never hits the file system (Application/Module are concrete classes).
        ClearStaticCache();
        SeedStaticCache(
            Array.Empty<LiquidFilterInfo>(),
            Array.Empty<LiquidTagInfo>());

        _sut = new LiquidHelperDictionaryService(
            _contentDefinitionManager,
            Substitute.For<IApplicationContext>());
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
    public async Task GetDictionaryAsync_LinkField_ReturnsUrlAndTextProperties()
    {
        var type = ContentDefinitionFixture.CreateSimpleType("Page", "Page",
            ContentDefinitionFixture.CreateField("Website", "LinkField", includeInHelper: true));

        _contentDefinitionManager.ListTypeDefinitionsAsync()
            .Returns(new[] { type });

        var result = await _sut.GetDictionaryAsync();

        result.ContentFields.Should().HaveCount(2);
        result.ContentFields.Select(f => f.PropertyName)
            .Should().BeEquivalentTo(new[] { "Url", "Text" });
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
    public async Task GetDictionaryAsync_UnknownFieldType_DefaultsToTextProperty()
    {
        var type = ContentDefinitionFixture.CreateSimpleType("Page", "Page",
            ContentDefinitionFixture.CreateField("Custom", "SomeCustomField", includeInHelper: true));

        _contentDefinitionManager.ListTypeDefinitionsAsync()
            .Returns(new[] { type });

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
    [InlineData("LinkField", new[] { "Url", "Text" })]
    [InlineData("ContentPickerField", new[] { "ContentItemIds" })]
    [InlineData("MediaField", new[] { "Paths" })]
    [InlineData("TaxonomyField", new[] { "TermContentItemIds" })]
    [InlineData("MultiTextField", new[] { "Values" })]
    [InlineData("UserPickerField", new[] { "UserIds" })]
    [InlineData("LocalizationSetContentPickerField", new[] { "LocalizationSets" })]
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
    public async Task GetDictionaryAsync_ReturnsAllThreeCollections()
    {
        _contentDefinitionManager.ListTypeDefinitionsAsync()
            .Returns(Array.Empty<ContentTypeDefinition>());

        var result = await _sut.GetDictionaryAsync();

        result.Should().NotBeNull();
        result.Filters.Should().NotBeNull();
        result.Tags.Should().NotBeNull();
        result.ContentFields.Should().NotBeNull();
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

    #region Helpers

    private static void SeedStaticCache(
        IReadOnlyList<LiquidFilterInfo> filters,
        IReadOnlyList<LiquidTagInfo> tags)
    {
        var type = typeof(LiquidHelperDictionaryService);
        const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Static;

        type.GetField("_cachedFilters", flags)!.SetValue(null, filters);
        type.GetField("_cachedTags", flags)!.SetValue(null, tags);
    }

    private static void ClearStaticCache()
    {
        var type = typeof(LiquidHelperDictionaryService);
        const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Static;

        type.GetField("_cachedFilters", flags)?.SetValue(null, null);
        type.GetField("_cachedTags", flags)?.SetValue(null, null);
    }

    #endregion
}
