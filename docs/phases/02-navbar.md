# Phase 2: Navbar Button

## Goal
Add a button to the OrchardCore admin toolbar that will trigger the Liquid Helper modal. Register CSS/JS resources.

## Checklist
- [ ] Create `DisplayDrivers/LiquidHelperNavbarDisplayDriver.cs`
- [ ] Create `Views/LiquidHelperNavbar.cshtml`
- [ ] Create `ResourceManifest.cs`
- [ ] Create placeholder `wwwroot/Scripts/liquid-helper.js`
- [ ] Create placeholder `wwwroot/Styles/liquid-helper.css`
- [ ] Register driver and resource config in `Startup.cs`
- [ ] Button visible in admin toolbar

## Depends On
- Phase 1 (Scaffolding)

## Files to Create

### 1. `src/Buzz.OrchardCore.LiquidHelper/DisplayDrivers/LiquidHelperNavbarDisplayDriver.cs`

```csharp
using OrchardCore.Admin.Models;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.Views;

namespace Buzz.OrchardCore.LiquidHelper.DisplayDrivers;

public sealed class LiquidHelperNavbarDisplayDriver : DisplayDriver<Navbar>
{
    public override IDisplayResult Display(Navbar model, BuildDisplayContext context)
    {
        return View("LiquidHelperNavbar", model)
            .Location("Detail", "Content:15");
    }
}
```

**Key points**:
- `DisplayDriver<Navbar>` is the OC 2.x pattern for toolbar items
- `Location("Detail", "Content:15")` — position after built-in items (adjust number to reorder)
- The shape name `"LiquidHelperNavbar"` maps to `Views/LiquidHelperNavbar.cshtml`

### 2. `src/Buzz.OrchardCore.LiquidHelper/Views/LiquidHelperNavbar.cshtml`

```html
@using OrchardCore.ResourceManagement

@inject IResourceManager ResourceManager

@{
    ResourceManager.RegisterResource("script", "liquid-helper").AtFoot();
    ResourceManager.RegisterResource("stylesheet", "liquid-helper").AtHead();
}

<button id="liquid-helper-btn"
        type="button"
        class="btn btn-sm btn-outline-secondary"
        title="Liquid Helper"
        data-bs-toggle="modal"
        data-bs-target="#liquidHelperModal">
    <i class="fa-solid fa-code"></i>
    <span class="d-none d-md-inline ms-1">Liquid</span>
</button>

<!-- Modal shell (Vue app mounts inside) -->
<div class="modal fade" id="liquidHelperModal" tabindex="-1"
     aria-labelledby="liquidHelperModalLabel" aria-hidden="true">
    <div class="modal-dialog modal-lg modal-dialog-scrollable">
        <div class="modal-content">
            <div class="modal-header">
                <h5 class="modal-title" id="liquidHelperModalLabel">
                    Liquid Helper
                </h5>
                <button type="button" class="btn-close"
                        data-bs-dismiss="modal" aria-label="Close"></button>
            </div>
            <div class="modal-body" id="liquid-helper-app">
                <!-- Vue app mounts here in Phase 7 -->
                <p class="text-muted">Loading...</p>
            </div>
        </div>
    </div>
</div>
```

**Key points**:
- Uses Bootstrap 5 classes (already loaded in OC admin)
- Font Awesome icon (`fa-code`) — already available in OC admin
- The `#liquid-helper-app` div is where the Vue app will mount (Phase 7)
- Resources are registered via `IResourceManager` in the view itself

### 3. `src/Buzz.OrchardCore.LiquidHelper/ResourceManifest.cs`

```csharp
using Microsoft.Extensions.Options;
using OrchardCore.ResourceManagement;

namespace Buzz.OrchardCore.LiquidHelper;

public sealed class ResourceManifest
    : IConfigureOptions<ResourceManagementOptions>
{
    private static readonly OrchardCore.ResourceManagement.ResourceManifest _manifest;

    static ResourceManifest()
    {
        _manifest = new OrchardCore.ResourceManagement.ResourceManifest();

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

> **Note**: The class name `ResourceManifest` collides with `OrchardCore.ResourceManagement.ResourceManifest`. Fully-qualify the OC type in the static field and constructor, or rename the class to `ResourceManifestConfiguration`. Check which pattern `Buzz.OrchardCore.Events` uses and follow that.

### 4. Placeholder `wwwroot/Scripts/liquid-helper.js`

```javascript
// Liquid Helper — Vue app placeholder
// Full implementation in Phase 7
console.log('Liquid Helper module loaded');
```

### 5. Placeholder `wwwroot/Styles/liquid-helper.css`

```css
/* Liquid Helper — styles placeholder */
/* Full implementation in Phase 11 */
```

### 6. Startup.cs Additions

```csharp
using Buzz.OrchardCore.LiquidHelper.DisplayDrivers;
using Microsoft.Extensions.Options;
using OrchardCore.Admin.Models;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.ResourceManagement;

// In ConfigureServices:
services.AddDisplayDriver<Navbar, LiquidHelperNavbarDisplayDriver>();
services.AddTransient<IConfigureOptions<ResourceManagementOptions>, ResourceManifest>();
```

## Verification

1. Build the solution
2. Run the sample site, complete OC setup
3. Enable the "Liquid Helper" feature in admin Features
4. Navigate to any admin page
5. Confirm: a "Liquid" button appears in the admin toolbar
6. Click it — an empty Bootstrap modal should open

## Notes

- The button uses `data-bs-toggle="modal"` so Bootstrap handles open/close natively — no custom JS needed at this stage
- The modal is intentionally bare — Phase 7 fills it with the Vue app
- Position `Content:15` puts it after most built-in buttons; adjust if needed
