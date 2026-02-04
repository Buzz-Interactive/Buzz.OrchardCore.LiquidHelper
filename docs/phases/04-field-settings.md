# Phase 4: Field Settings (Per-Field Opt-In)

## Goal
Add a "Include in Liquid Helper" checkbox to each content field's settings page in the content type editor. This controls whether the field appears in the helper's dictionary.

## Checklist
- [ ] Create `Models/LiquidHelperFieldSettings.cs`
- [ ] Create `ViewModels/LiquidHelperFieldSettingsViewModel.cs`
- [ ] Create `DisplayDrivers/LiquidHelperFieldSettingsDisplayDriver.cs`
- [ ] Create `Views/LiquidHelperFieldSettings_Edit.cshtml`
- [ ] Register driver in `Startup.cs`
- [ ] Checkbox appears in field settings when editing a content type

## Depends On
- Phase 1 (Scaffolding)

## OC Pattern Reference

This follows the exact same pattern as:
- `ContentPickerFieldLuceneEditorSettingsDriver` — adds a Lucene index checkbox to ContentPicker fields
- The base class `ContentPartFieldDefinitionDisplayDriver` (not generic) applies to **all** field types

**Important**: Use the non-generic `ContentPartFieldDefinitionDisplayDriver` (not `ContentPartFieldDefinitionDisplayDriver<TField>`) so the checkbox appears on every field type, not just a specific one.

## Files to Create

All files in `src/Buzz.OrchardCore.LiquidHelper/`.

### 1. `Models/LiquidHelperFieldSettings.cs`

```csharp
namespace Buzz.OrchardCore.LiquidHelper.Models;

/// <summary>
/// Stored as part of the content type definition on each field.
/// Retrieved via field.GetSettings&lt;LiquidHelperFieldSettings&gt;().
/// </summary>
public sealed class LiquidHelperFieldSettings
{
    /// <summary>
    /// When true, this field will appear in the Liquid Helper dictionary.
    /// Defaults to false so fields must be explicitly opted in.
    /// </summary>
    public bool IncludeInHelper { get; set; }
}
```

### 2. `ViewModels/LiquidHelperFieldSettingsViewModel.cs`

```csharp
namespace Buzz.OrchardCore.LiquidHelper.ViewModels;

public class LiquidHelperFieldSettingsViewModel
{
    public bool IncludeInHelper { get; set; }
}
```

### 3. `DisplayDrivers/LiquidHelperFieldSettingsDisplayDriver.cs`

```csharp
using Buzz.OrchardCore.LiquidHelper.Models;
using Buzz.OrchardCore.LiquidHelper.ViewModels;
using OrchardCore.ContentManagement.Metadata.Models;
using OrchardCore.ContentTypes.Editors;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.Views;

namespace Buzz.OrchardCore.LiquidHelper.DisplayDrivers;

public sealed class LiquidHelperFieldSettingsDisplayDriver
    : ContentPartFieldDefinitionDisplayDriver
{
    public override IDisplayResult Edit(
        ContentPartFieldDefinition model,
        BuildEditorContext context)
    {
        return Initialize<LiquidHelperFieldSettingsViewModel>(
            "LiquidHelperFieldSettings_Edit",
            viewModel =>
            {
                var settings = model.GetSettings<LiquidHelperFieldSettings>();
                viewModel.IncludeInHelper = settings.IncludeInHelper;
            })
            .Location("Content:11");
    }

    public override async Task<IDisplayResult> UpdateAsync(
        ContentPartFieldDefinition model,
        UpdatePartFieldEditorContext context)
    {
        var viewModel = new LiquidHelperFieldSettingsViewModel();
        await context.Updater.TryUpdateModelAsync(viewModel, Prefix);

        context.Builder.WithSettings(new LiquidHelperFieldSettings
        {
            IncludeInHelper = viewModel.IncludeInHelper,
        });

        return Edit(model, context);
    }
}
```

**Key points**:
- `ContentPartFieldDefinitionDisplayDriver` (non-generic) — applies to ALL field types
- `model.GetSettings<LiquidHelperFieldSettings>()` reads the stored setting
- `context.Builder.WithSettings(...)` persists the setting into the content type definition
- `Location("Content:11")` places it after most built-in field settings
- `Prefix` is inherited — ensures form fields don't collide with other drivers

### 4. `Views/LiquidHelperFieldSettings_Edit.cshtml`

```html
@model Buzz.OrchardCore.LiquidHelper.ViewModels.LiquidHelperFieldSettingsViewModel

<div class="mb-3">
    <div class="form-check">
        <input asp-for="IncludeInHelper" class="form-check-input" type="checkbox" />
        <label asp-for="IncludeInHelper" class="form-check-label">
            Include in Liquid Helper
        </label>
        <span class="hint">
            When checked, this field will appear in the Liquid Helper reference
            modal with its access path.
        </span>
    </div>
</div>
```

### 5. Startup.cs Addition

```csharp
using Buzz.OrchardCore.LiquidHelper.DisplayDrivers;
using OrchardCore.ContentTypes.Editors;

// In ConfigureServices:
services.AddContentPartFieldDefinitionDisplayDriver<LiquidHelperFieldSettingsDisplayDriver>();
```

## How Settings Are Stored

The `LiquidHelperFieldSettings` object is serialized into the content type definition JSON:

```json
{
  "ContentTypeDefinition": {
    "Parts": [{
      "PartDefinition": {
        "Fields": [{
          "Name": "Subtitle",
          "FieldDefinition": { "Name": "TextField" },
          "Settings": {
            "LiquidHelperFieldSettings": {
              "IncludeInHelper": true
            }
          }
        }]
      }
    }]
  }
}
```

The dictionary service (Phase 5) reads this via:
```csharp
field.GetSettings<LiquidHelperFieldSettings>().IncludeInHelper
```

## Verification

1. Build and run the sample site
2. Enable the Liquid Helper feature
3. Go to Content > Content Definition > edit any content type
4. Click "Edit" on any field
5. Confirm: "Include in Liquid Helper" checkbox appears
6. Check the box, save, re-open — checkbox should remain checked
7. Uncheck, save, re-open — checkbox should be unchecked

## Dependencies on Other Phases
- **Blocks**: Phase 5 (Dictionary Service reads these settings)
