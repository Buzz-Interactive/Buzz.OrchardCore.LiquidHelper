# Phase 3: Data Models

## Goal
Create the C# model classes that represent Liquid filters, tags, and content type field paths. These are used by the dictionary service (Phase 5) and serialized as JSON by the API (Phase 6).

## Checklist
- [ ] Create `Models/LiquidFilterInfo.cs`
- [ ] Create `Models/LiquidTagInfo.cs`
- [ ] Create `Models/ContentTypeFieldPath.cs`
- [ ] Create `Models/LiquidHelperApiResponse.cs`
- [ ] Project compiles

## Depends On
- Phase 1 (Scaffolding)

## Files to Create

### 1. `Models/LiquidFilterInfo.cs`

```csharp
namespace BuzzInteractive.LiquidHelper.Models;

public sealed class LiquidFilterInfo
{
    /// <summary>
    /// Filter name, e.g. "slugify", "date", "json".
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Short description of what the filter does.
    /// </summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// Usage syntax, e.g. "{{ value | slugify }}".
    /// </summary>
    public string Syntax { get; set; } = string.Empty;

    /// <summary>
    /// Example with sample values.
    /// </summary>
    public string Example { get; set; } = string.Empty;

    /// <summary>
    /// Category for grouping: "String", "Array", "Math", "Date",
    /// "Content", "Shape", "Url", "Other".
    /// </summary>
    public string Category { get; set; } = string.Empty;

    /// <summary>
    /// Source module, e.g. "Fluid", "OrchardCore.Liquid",
    /// "OrchardCore.Contents".
    /// </summary>
    public string Source { get; set; } = string.Empty;
}
```

### 2. `Models/LiquidTagInfo.cs`

```csharp
namespace BuzzInteractive.LiquidHelper.Models;

public sealed class LiquidTagInfo
{
    /// <summary>
    /// Tag name, e.g. "for", "if", "assign", "cache", "shape".
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Short description.
    /// </summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// Usage syntax with block structure if applicable.
    /// </summary>
    public string Syntax { get; set; } = string.Empty;

    /// <summary>
    /// Example with sample values.
    /// </summary>
    public string Example { get; set; } = string.Empty;

    /// <summary>
    /// Category: "Control Flow", "Iteration", "Variable",
    /// "OrchardCore", "Other".
    /// </summary>
    public string Category { get; set; } = string.Empty;

    /// <summary>
    /// Source module.
    /// </summary>
    public string Source { get; set; } = string.Empty;

    /// <summary>
    /// Whether this is a block tag (has an end tag).
    /// </summary>
    public bool IsBlock { get; set; }
}
```

### 3. `Models/ContentTypeFieldPath.cs`

```csharp
namespace BuzzInteractive.LiquidHelper.Models;

public sealed class ContentTypeFieldPath
{
    /// <summary>
    /// Content type technical name, e.g. "BlogPost".
    /// </summary>
    public string ContentType { get; set; } = string.Empty;

    /// <summary>
    /// Content type display name, e.g. "Blog Post".
    /// </summary>
    public string ContentTypeDisplayName { get; set; } = string.Empty;

    /// <summary>
    /// Part technical name, e.g. "BlogPost" (named part) or "TitlePart".
    /// </summary>
    public string PartName { get; set; } = string.Empty;

    /// <summary>
    /// Part display name.
    /// </summary>
    public string PartDisplayName { get; set; } = string.Empty;

    /// <summary>
    /// Field technical name, e.g. "Subtitle".
    /// </summary>
    public string FieldName { get; set; } = string.Empty;

    /// <summary>
    /// Field display name.
    /// </summary>
    public string FieldDisplayName { get; set; } = string.Empty;

    /// <summary>
    /// Field type, e.g. "TextField", "HtmlField", "NumericField".
    /// </summary>
    public string FieldType { get; set; } = string.Empty;

    /// <summary>
    /// The property to access on the field, e.g. "Text", "Html", "Value".
    /// </summary>
    public string PropertyName { get; set; } = string.Empty;

    /// <summary>
    /// Full Liquid expression path for Template context.
    /// e.g. "Model.ContentItem.Content.BlogPost.Subtitle.Text"
    /// </summary>
    public string TemplatePath { get; set; } = string.Empty;

    /// <summary>
    /// Full Liquid expression path for Workflow context.
    /// e.g. "ContentItem.Content.BlogPost.Subtitle.Text"
    /// </summary>
    public string WorkflowPath { get; set; } = string.Empty;
}
```

### 4. `Models/LiquidHelperApiResponse.cs`

```csharp
using System.Collections.Generic;

namespace BuzzInteractive.LiquidHelper.Models;

public sealed class LiquidHelperApiResponse
{
    public IReadOnlyList<LiquidFilterInfo> Filters { get; set; }
        = [];

    public IReadOnlyList<LiquidTagInfo> Tags { get; set; }
        = [];

    public IReadOnlyList<ContentTypeFieldPath> ContentFields { get; set; }
        = [];
}
```

## Field Type → Property Mapping

The dictionary service (Phase 5) needs to know which property to use for each field type. This mapping is used when building `ContentTypeFieldPath.PropertyName`:

| Field Type | Property | Notes |
|---|---|---|
| `TextField` | `Text` | Plain text value |
| `HtmlField` | `Html` | Raw HTML string |
| `NumericField` | `Value` | Decimal number |
| `BooleanField` | `Value` | true/false |
| `DateField` | `Value` | ISO date string |
| `DateTimeField` | `Value` | ISO datetime string |
| `TimeField` | `Value` | TimeSpan |
| `LinkField` | `Url`, `Text` | Two properties |
| `ContentPickerField` | `ContentItemIds` | Array of IDs |
| `MediaField` | `Paths` | Array of media paths |
| `TaxonomyField` | `TermContentItemIds` | Array of term IDs |
| `MultiTextField` | `Values` | Array of strings |
| `UserPickerField` | `UserIds` | Array of user IDs |
| `LocalizationSetContentPickerField` | `LocalizationSets` | Array of set IDs |

This mapping will be hardcoded in the dictionary service as a static dictionary.

## Verification

```bash
dotnet build
```

No runtime verification needed — these are just data classes.

## Dependencies on Other Phases
- **Blocks**: Phase 5 (Dictionary Service), Phase 6 (API)
