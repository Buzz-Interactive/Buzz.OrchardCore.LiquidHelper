# Architecture

## Module Identity

- **Module ID**: `BuzzInteractive.LiquidHelper`
- **Feature ID**: `BuzzInteractive.LiquidHelper`
- **Namespace**: `BuzzInteractive.LiquidHelper`
- **Target**: OrchardCore 2.x (stable branch)

## OrchardCore Patterns Used

### 1. DisplayDriver<Navbar> — Navbar Button

OC 2.x uses `DisplayDriver<Navbar>` to add items to the admin toolbar. The driver returns a shape that renders as a button.

**Reference implementations**:
- `UserMenuNavbarDisplayDriver` → `OrchardCore.Users.Drivers`
- `VisitSiteNavbarDisplayDriver` → `OrchardCore.Admin.Drivers`
- `NotificationNavbarDisplayDriver` → `OrchardCore.Notifications.Drivers`

**Pattern**:
```csharp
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
- `ContentPickerFieldLuceneEditorSettingsDriver` → `OrchardCore.Search.Lucene.Settings`
- `ContentPickerFieldElasticEditorSettingsDriver` → `OrchardCore.Search.Elasticsearch.Drivers`

**Pattern**:
```csharp
public sealed class LiquidHelperFieldSettingsDriver : ContentPartFieldDefinitionDisplayDriver
{
    public override IDisplayResult Edit(ContentPartFieldDefinition model, BuildEditorContext context)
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
services.AddContentPartFieldDefinitionDisplayDriver<LiquidHelperFieldSettingsDriver>();
```

### 3. ResourceManagementOptionsConfiguration — Scripts & Styles

Registers JS/CSS resources that can be required by shape templates.

**Reference implementations**:
- `OrchardCore.ContentPreview.ResourceManagementOptionsConfiguration`
- `OrchardCore.Media.ResourceManagementOptionsConfiguration`

**Pattern**:
```csharp
public sealed class ResourceManagementOptionsConfiguration
    : IConfigureOptions<ResourceManagementOptions>
{
    private static readonly ResourceManifest _manifest;

    static ResourceManagementOptionsConfiguration()
    {
        _manifest = new ResourceManifest();

        _manifest
            .DefineScript("liquid-helper")
            .SetUrl("~/BuzzInteractive.LiquidHelper/Scripts/liquid-helper.js")
            .SetVersion("1.0.0");

        _manifest
            .DefineStyle("liquid-helper")
            .SetUrl("~/BuzzInteractive.LiquidHelper/Styles/liquid-helper.css")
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

**Reference implementations**:
- `OrchardCore.Admin.Controllers.AdminController`
- `OrchardCore.Demo.Controllers.ContentApiController`

**Pattern**:
```csharp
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
- `ListTypeDefinitions()` — all content types
- Each type has `.Parts` → each part has `.PartDefinition.Fields`
- Each field has `.GetSettings<T>()` for custom settings

### 6. Manifest.cs — Module Declaration

**Pattern**:
```csharp
using OrchardCore.Modules.Manifest;

[assembly: Module(
    Name = "Liquid Helper",
    Author = "Buzz Interactive",
    Website = "https://buzzinteractive.com",
    Version = "1.0.0",
    Description = "Provides a searchable Liquid reference modal in the admin toolbar.",
    Category = "Content",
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
