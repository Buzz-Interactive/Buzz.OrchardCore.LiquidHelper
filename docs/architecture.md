# Architecture

## Module Identity

- **Module ID**: `Buzz.OrchardCore.LiquidHelper`
- **Feature ID**: `Buzz.OrchardCore.LiquidHelper`
- **Namespace**: `Buzz.OrchardCore.LiquidHelper`
- **Target**: OrchardCore 2.x (stable branch, version tracked in `Common.props`)

## Project Layout Convention

Follows the same structure as `Buzz.OrchardCore.Events`:

```
├── Common.props              # Shared version variables (OrchardCoreVersion, etc.)
├── NuGet.config              # NuGet + CloudSmith + BuzzNuGet feeds
├── Buzz.OrchardCore.LiquidHelper.sln
├── src/
│   ├── Directory.Build.props     # Imports Common.props, sets target framework
│   ├── Directory.Build.targets   # Central package version management
│   └── Buzz.OrchardCore.LiquidHelper/
├── samples/
│   ├── Directory.Build.props
│   ├── Directory.Build.targets
│   └── Buzz.OrchardCore.LiquidHelper.Sample.Web/
└── tests/
    ├── Directory.Build.props
    └── Buzz.OrchardCore.LiquidHelper.Tests/
```

## OrchardCore Patterns Used

### 1. DisplayDriver<Navbar> — Navbar Button

OC 2.x uses `DisplayDriver<Navbar>` to add items to the admin toolbar. The driver returns a shape that renders as a button.

**Reference implementations**:
- `UserMenuNavbarDisplayDriver` — `OrchardCore.Users.Drivers`
- `VisitSiteNavbarDisplayDriver` — `OrchardCore.Admin.Drivers`
- `NotificationNavbarDisplayDriver` — `OrchardCore.Notifications.Drivers`

**Pattern**:
```csharp
namespace Buzz.OrchardCore.LiquidHelper.DisplayDrivers;

public sealed class LiquidHelperNavbarDisplayDriver : DisplayDriver<Navbar>
{
    public override IDisplayResult Display(Navbar model, BuildDisplayContext context)
    {
        return View("LiquidHelperNavbar", model)
            .Location("Detail", "Content:5");
    }
}
```

**Registration in Startup.cs**:
```csharp
services.AddDisplayDriver<Navbar, LiquidHelperNavbarDisplayDriver>();
```

### 2. ContentPartFieldDefinitionDisplayDriver — Per-Field Settings

Adds a settings section to each content field's configuration in the content type editor. Used by Lucene/Elasticsearch to add per-field indexing checkboxes.

**Reference implementations**:
- `ContentPickerFieldLuceneEditorSettingsDriver` — `OrchardCore.Search.Lucene.Settings`
- `ContentPickerFieldElasticEditorSettingsDriver` — `OrchardCore.Search.Elasticsearch.Drivers`

**Pattern**:
```csharp
namespace Buzz.OrchardCore.LiquidHelper.DisplayDrivers;

public sealed class LiquidHelperFieldSettingsDisplayDriver
    : ContentPartFieldDefinitionDisplayDriver
{
    public override IDisplayResult Edit(ContentPartFieldDefinition model,
        BuildEditorContext context)
    {
        return Initialize<LiquidHelperFieldSettingsViewModel>(
            "LiquidHelperFieldSettings_Edit",
            vm =>
            {
                var settings = model.GetSettings<LiquidHelperFieldSettings>();
                vm.IncludeInHelper = settings.IncludeInHelper;
            })
            .Location("Content:11");
    }

    public override async Task<IDisplayResult> UpdateAsync(
        ContentPartFieldDefinition model,
        UpdatePartFieldEditorContext context)
    {
        var vm = new LiquidHelperFieldSettingsViewModel();
        await context.Updater.TryUpdateModelAsync(vm, Prefix);
        context.Builder.WithSettings(new LiquidHelperFieldSettings
        {
            IncludeInHelper = vm.IncludeInHelper
        });
        return Edit(model, context);
    }
}
```

**Registration in Startup.cs**:
```csharp
services.AddContentPartFieldDefinitionDisplayDriver<LiquidHelperFieldSettingsDisplayDriver>();
```

### 3. ResourceManifest.cs — Scripts & Styles

Registers JS/CSS resources that can be required by shape templates. Convention uses a separate `ResourceManifest.cs` file (not `ResourceManagementOptionsConfiguration`).

**Reference**: `Buzz.OrchardCore.Events.ResourceManifest`

**Pattern**:
```csharp
namespace Buzz.OrchardCore.LiquidHelper;

public sealed class ResourceManifest
    : IConfigureOptions<ResourceManagementOptions>
{
    private static readonly ResourceManifest _manifest;

    static ResourceManifest()
    {
        _manifest = new ResourceManifest();

        _manifest
            .DefineScript("liquid-helper")
            .SetUrl("~/Buzz.OrchardCore.LiquidHelper/Scripts/liquid-helper.js")
            .SetVersion("1.0.0");

        _manifest
            .DefineStyle("liquid-helper")
            .SetUrl("~/Buzz.OrchardCore.LiquidHelper/Styles/liquid-helper.css")
            .SetVersion("1.0.0");
    }

    public void Configure(ResourceManagementOptions options)
    {
        options.ResourceManifests.Add(_manifest);
    }
}
```

### 4. Admin Controller — API Endpoint

Admin-only controller that serves the dictionary data as JSON.

**Pattern**:
```csharp
namespace Buzz.OrchardCore.LiquidHelper.Controllers;

[Admin("LiquidHelper/{action}", "LiquidHelper.{action}")]
public sealed class LiquidHelperAdminController : Controller
{
    [HttpGet]
    public async Task<IActionResult> Dictionary()
    {
        // Returns JSON from ILiquidHelperDictionaryService
    }
}
```

### 5. IContentDefinitionManager — Content Type Discovery

Used to enumerate all content types, parts, and fields at runtime.

**Key methods**:
- `ListTypeDefinitionsAsync()` — all content types
- Each type has `.Parts` — each part has `.PartDefinition.Fields`
- Each field has `.GetSettings<T>()` for custom settings

### 6. Manifest.cs — Module Declaration

Follows the Buzz convention with `Id` field and `Category = "Buzz CMS"`:

```csharp
using OrchardCore.Modules.Manifest;

[assembly: Module(
    Name = "Liquid Helper",
    Id = "Buzz.OrchardCore.LiquidHelper",
    Author = "Buzz Interactive",
    Website = "https://buzzinteractive.co.uk",
    Version = "1.0.0",
    Description = "Provides a searchable Liquid reference modal in the admin toolbar.",
    Category = "Buzz CMS",
    Dependencies = new[]
    {
        "OrchardCore.Admin",
        "OrchardCore.ContentTypes",
        "OrchardCore.Liquid",
        "OrchardCore.Resources"
    }
)]
```

## Data Flow

```
┌─────────────┐     click      ┌──────────────┐
│ Navbar      │ ──────────────→│ Bootstrap    │
│ Button      │                │ Modal        │
└─────────────┘                └──────┬───────┘
                                      │ fetch
                                      ▼
                               ┌──────────────┐
                               │ Admin API    │
                               │ /Dictionary  │
                               └──────┬───────┘
                                      │
                        ┌─────────────┼─────────────┐
                        ▼             ▼             ▼
                 ┌────────────┐ ┌──────────┐ ┌───────────┐
                 │ Static     │ │ Content  │ │ Field     │
                 │ JSON       │ │ Def Mgr  │ │ Settings  │
                 │ (filters)  │ │ (types)  │ │ (opt-in)  │
                 └────────────┘ └──────────┘ └───────────┘
```

## Expression Context

The helper generates different Liquid expressions depending on where they'll be used:

| Context | Content Field Path | Example |
|---|---|---|
| **Template** | `Model.ContentItem.Content.{Part}.{Field}.{Prop}` | `{{ Model.ContentItem.Content.BlogPost.Subtitle.Text }}` |
| **Workflow** | `ContentItem.Content.{Part}.{Field}.{Prop}` | `{{ ContentItem.Content.BlogPost.Subtitle.Text }}` |
| **Widget** | `assign` + path | `{% assign val = Model.ContentItem.Content... %}` |

## Editor Insertion Strategy

| Editor | Detection | Insert Method | Fallback |
|---|---|---|---|
| Monaco | `document.querySelector('.monaco-editor')` + `monaco.editor.getModels()` | `editor.executeEdits()` | Clipboard |
| Textarea | `document.activeElement.tagName === 'TEXTAREA'` | `selectionStart`/`selectionEnd` manipulation | Clipboard |
| Trumbowyg | `document.querySelector('.trumbowyg-editor')` | `document.execCommand('insertText')` | Clipboard |
| None | No editor detected | — | Clipboard only |

## Test Strategy

Unit tests using xunit + NSubstitute + FluentAssertions. Focus on:
- **Dictionary service**: manifest loading, content type enumeration, field filtering
- **Field property mapping**: all field types resolve to correct properties
- **Expression generation**: correct paths for each context (template/workflow/widget)

Integration testing is done manually via the `samples/` project.
