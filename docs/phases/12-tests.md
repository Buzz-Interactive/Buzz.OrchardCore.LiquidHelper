# Phase 12: Tests

## Goal
Create an xunit test project following the Buzz convention (xunit + NSubstitute + FluentAssertions) with unit tests for the dictionary service, field property mapping, and expression path generation.

## Checklist
- [ ] Create `tests/Buzz.OrchardCore.LiquidHelper.Tests/Buzz.OrchardCore.LiquidHelper.Tests.csproj`
- [ ] Add test project to solution
- [ ] Create `Fixtures/ContentDefinitionFixture.cs` — helper to build mock content type definitions
- [ ] Create `Services/LiquidHelperDictionaryServiceTests.cs`
- [ ] All tests pass with `dotnet test`

## Depends On
- Phase 1 (Scaffolding — solution structure)
- Phase 3 (Data Models)
- Phase 5 (Dictionary Service)

## Reference
Modelled on `Buzz.OrchardCore.Events.Tests` — same test framework, same conventions.

## Files to Create

### 1. `tests/Buzz.OrchardCore.LiquidHelper.Tests/Buzz.OrchardCore.LiquidHelper.Tests.csproj`

```xml
<Project Sdk="Microsoft.NET.Sdk">

  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <IsPackable>false</IsPackable>
    <IsTestProject>true</IsTestProject>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="Microsoft.NET.Test.Sdk" Version="17.8.0" />
    <PackageReference Include="xunit" Version="2.6.6" />
    <PackageReference Include="xunit.runner.visualstudio" Version="2.5.6">
      <IncludeAssets>runtime; build; native; contentfiles; analyzers; buildtransitive</IncludeAssets>
      <PrivateAssets>all</PrivateAssets>
    </PackageReference>
    <PackageReference Include="coverlet.collector" Version="6.0.0">
      <IncludeAssets>runtime; build; native; contentfiles; analyzers; buildtransitive</IncludeAssets>
      <PrivateAssets>all</PrivateAssets>
    </PackageReference>
    <PackageReference Include="NSubstitute" Version="5.1.0" />
    <PackageReference Include="FluentAssertions" Version="6.12.0" />
  </ItemGroup>

  <ItemGroup>
    <ProjectReference Include="..\..\src\Buzz.OrchardCore.LiquidHelper\Buzz.OrchardCore.LiquidHelper.csproj" />
  </ItemGroup>

</Project>
```

### 2. Add to solution

```bash
dotnet sln Buzz.OrchardCore.LiquidHelper.sln add \
    tests/Buzz.OrchardCore.LiquidHelper.Tests/Buzz.OrchardCore.LiquidHelper.Tests.csproj \
    --solution-folder tests
```

### 3. `tests/Buzz.OrchardCore.LiquidHelper.Tests/Fixtures/ContentDefinitionFixture.cs`

Helper class to build mock `ContentTypeDefinition` objects for testing the dictionary service without needing a running OC instance.

```csharp
using Buzz.OrchardCore.LiquidHelper.Models;
using Newtonsoft.Json.Linq;
using OrchardCore.ContentManagement.Metadata.Models;

namespace Buzz.OrchardCore.LiquidHelper.Tests.Fixtures;

/// <summary>
/// Builds ContentTypeDefinition objects for testing.
/// These mirror the shape of real OC content type definitions.
/// </summary>
public static class ContentDefinitionFixture
{
    /// <summary>
    /// Creates a ContentTypeDefinition with one part containing one field.
    /// The field has LiquidHelperFieldSettings.IncludeInHelper set to the
    /// given value.
    /// </summary>
    public static ContentTypeDefinition CreateType(
        string typeName,
        string partName,
        string fieldName,
        string fieldType,
        bool includeInHelper)
    {
        // Build field settings JSON
        var fieldSettings = new JObject();
        if (includeInHelper)
        {
            fieldSettings["LiquidHelperFieldSettings"] = new JObject
            {
                ["IncludeInHelper"] = true,
            };
        }

        var fieldDefinition = new ContentFieldDefinition(fieldType);
        var partFieldDefinition = new ContentPartFieldDefinition(
            fieldDefinition,
            fieldName,
            fieldSettings)
        {
            // DisplayName handled via settings
        };

        var partDefinition = new ContentPartDefinition(
            partName,
            new[] { partFieldDefinition },
            new JObject());

        var typePartDefinition = new ContentTypePartDefinition(
            partName,
            partDefinition,
            new JObject());

        return new ContentTypeDefinition(
            typeName,
            typeName, // displayName
            new[] { typePartDefinition },
            new JObject());
    }

    /// <summary>
    /// Creates a type with multiple fields, each with varying opt-in settings.
    /// </summary>
    public static ContentTypeDefinition CreateTypeWithFields(
        string typeName,
        string partName,
        params (string fieldName, string fieldType, bool includeInHelper)[] fields)
    {
        var partFieldDefinitions = new List<ContentPartFieldDefinition>();

        foreach (var (fieldName, fieldType, includeInHelper) in fields)
        {
            var fieldSettings = new JObject();
            if (includeInHelper)
            {
                fieldSettings["LiquidHelperFieldSettings"] = new JObject
                {
                    ["IncludeInHelper"] = true,
                };
            }

            var fieldDef = new ContentFieldDefinition(fieldType);
            partFieldDefinitions.Add(new ContentPartFieldDefinition(
                fieldDef, fieldName, fieldSettings));
        }

        var partDefinition = new ContentPartDefinition(
            partName,
            partFieldDefinitions,
            new JObject());

        var typePartDefinition = new ContentTypePartDefinition(
            partName,
            partDefinition,
            new JObject());

        return new ContentTypeDefinition(
            typeName,
            typeName,
            new[] { typePartDefinition },
            new JObject());
    }
}
```

> **Note**: The exact `ContentTypeDefinition` constructor signatures may vary between OC versions. Verify against the OC 2.x API and adjust if needed. The key thing is that `GetSettings<T>()` reads from the `Settings` JObject on the field definition.

### 4. `tests/Buzz.OrchardCore.LiquidHelper.Tests/Services/LiquidHelperDictionaryServiceTests.cs`

```csharp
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

public class LiquidHelperDictionaryServiceTests
{
    private readonly IContentDefinitionManager _contentDefinitionManager;
    private readonly IModuleFileProvider _moduleFileProvider;
    private readonly LiquidHelperDictionaryService _service;

    public LiquidHelperDictionaryServiceTests()
    {
        _contentDefinitionManager = Substitute.For<IContentDefinitionManager>();
        _moduleFileProvider = Substitute.For<IModuleFileProvider>();
        _service = new LiquidHelperDictionaryService(
            _contentDefinitionManager,
            _moduleFileProvider);
    }

    [Fact]
    public async Task GetDictionaryAsync_ReturnsEmptyWhenNoTypes()
    {
        // Arrange
        _contentDefinitionManager
            .ListTypeDefinitionsAsync()
            .Returns(Enumerable.Empty<ContentTypeDefinition>());

        // Act
        var result = await _service.GetDictionaryAsync();

        // Assert
        result.ContentFields.Should().BeEmpty();
    }

    [Fact]
    public async Task GetDictionaryAsync_ExcludesFieldsNotOptedIn()
    {
        // Arrange
        var type = ContentDefinitionFixture.CreateType(
            "BlogPost", "BlogPost", "Subtitle", "TextField",
            includeInHelper: false);

        _contentDefinitionManager
            .ListTypeDefinitionsAsync()
            .Returns(new[] { type });

        // Act
        var result = await _service.GetDictionaryAsync();

        // Assert
        result.ContentFields.Should().BeEmpty();
    }

    [Fact]
    public async Task GetDictionaryAsync_IncludesOptedInTextField()
    {
        // Arrange
        var type = ContentDefinitionFixture.CreateType(
            "BlogPost", "BlogPost", "Subtitle", "TextField",
            includeInHelper: true);

        _contentDefinitionManager
            .ListTypeDefinitionsAsync()
            .Returns(new[] { type });

        // Act
        var result = await _service.GetDictionaryAsync();

        // Assert
        result.ContentFields.Should().HaveCount(1);
        var field = result.ContentFields[0];
        field.ContentType.Should().Be("BlogPost");
        field.PartName.Should().Be("BlogPost");
        field.FieldName.Should().Be("Subtitle");
        field.FieldType.Should().Be("TextField");
        field.PropertyName.Should().Be("Text");
        field.TemplatePath.Should().Be(
            "Model.ContentItem.Content.BlogPost.Subtitle.Text");
        field.WorkflowPath.Should().Be(
            "ContentItem.Content.BlogPost.Subtitle.Text");
    }

    [Fact]
    public async Task GetDictionaryAsync_MapsHtmlFieldCorrectly()
    {
        // Arrange
        var type = ContentDefinitionFixture.CreateType(
            "Article", "Article", "Body", "HtmlField",
            includeInHelper: true);

        _contentDefinitionManager
            .ListTypeDefinitionsAsync()
            .Returns(new[] { type });

        // Act
        var result = await _service.GetDictionaryAsync();

        // Assert
        result.ContentFields.Should().HaveCount(1);
        result.ContentFields[0].PropertyName.Should().Be("Html");
    }

    [Fact]
    public async Task GetDictionaryAsync_LinkFieldProducesTwoEntries()
    {
        // Arrange — LinkField has both Url and Text properties
        var type = ContentDefinitionFixture.CreateType(
            "Page", "Page", "ExternalLink", "LinkField",
            includeInHelper: true);

        _contentDefinitionManager
            .ListTypeDefinitionsAsync()
            .Returns(new[] { type });

        // Act
        var result = await _service.GetDictionaryAsync();

        // Assert
        result.ContentFields.Should().HaveCount(2);
        result.ContentFields.Select(f => f.PropertyName)
            .Should().Contain(new[] { "Url", "Text" });
    }

    [Fact]
    public async Task GetDictionaryAsync_MixedOptInFiltering()
    {
        // Arrange — one opted in, one opted out
        var type = ContentDefinitionFixture.CreateTypeWithFields(
            "BlogPost", "BlogPost",
            ("Subtitle", "TextField", true),
            ("InternalNote", "TextField", false));

        _contentDefinitionManager
            .ListTypeDefinitionsAsync()
            .Returns(new[] { type });

        // Act
        var result = await _service.GetDictionaryAsync();

        // Assert
        result.ContentFields.Should().HaveCount(1);
        result.ContentFields[0].FieldName.Should().Be("Subtitle");
    }

    [Theory]
    [InlineData("TextField", "Text")]
    [InlineData("HtmlField", "Html")]
    [InlineData("NumericField", "Value")]
    [InlineData("BooleanField", "Value")]
    [InlineData("DateField", "Value")]
    [InlineData("DateTimeField", "Value")]
    [InlineData("TimeField", "Value")]
    [InlineData("ContentPickerField", "ContentItemIds")]
    [InlineData("MediaField", "Paths")]
    [InlineData("TaxonomyField", "TermContentItemIds")]
    [InlineData("MultiTextField", "Values")]
    [InlineData("UserPickerField", "UserIds")]
    public async Task GetDictionaryAsync_MapsFieldTypeToCorrectProperty(
        string fieldType, string expectedProperty)
    {
        // Arrange
        var type = ContentDefinitionFixture.CreateType(
            "TestType", "TestType", "TestField", fieldType,
            includeInHelper: true);

        _contentDefinitionManager
            .ListTypeDefinitionsAsync()
            .Returns(new[] { type });

        // Act
        var result = await _service.GetDictionaryAsync();

        // Assert
        result.ContentFields.Should().Contain(f =>
            f.PropertyName == expectedProperty);
    }

    [Fact]
    public async Task GetDictionaryAsync_UnknownFieldTypeFallsBackToText()
    {
        // Arrange
        var type = ContentDefinitionFixture.CreateType(
            "TestType", "TestType", "Custom", "SomeCustomField",
            includeInHelper: true);

        _contentDefinitionManager
            .ListTypeDefinitionsAsync()
            .Returns(new[] { type });

        // Act
        var result = await _service.GetDictionaryAsync();

        // Assert
        result.ContentFields.Should().HaveCount(1);
        result.ContentFields[0].PropertyName.Should().Be("Text");
    }
}
```

## Test Categories

| Test Area | What It Tests | Count |
|---|---|---|
| Field opt-in filtering | Only opted-in fields appear | 3 |
| Field type mapping | Each field type maps to correct property | 12+ |
| Multi-property fields | LinkField produces two entries | 1 |
| Unknown field fallback | Unrecognized types fall back to "Text" | 1 |
| Path generation | Template and Workflow paths are correct | embedded in above |

## Future Test Additions

As later phases are implemented, consider adding:
- **Manifest loading tests**: Mock `IModuleFileProvider` to return test JSON, verify deserialization
- **API controller tests**: Verify authorization, response shape
- **Expression generation tests**: Verify context-specific output (template/workflow/widget)

## Verification

```bash
dotnet test Buzz.OrchardCore.LiquidHelper.sln
```

All tests should pass. Run with verbosity for details:

```bash
dotnet test --verbosity normal
```

## Dependencies on Other Phases
- None — this is the final phase (can run alongside Phase 11)
