# Buzz.OrchardCore.LiquidHelper

An OrchardCore module that adds a Liquid reference modal to the admin toolbar, providing quick access to filters, tags, and content field paths.

## Features

- **Filters** - All registered Liquid filters with syntax and descriptions
- **Tags** - OrchardCore Liquid tags with usage examples
- **Content Fields** - Paths to content fields marked for inclusion
- **Extensible** - Other modules can register their own items

## Installation

```bash
dotnet add package Buzz.OrchardCore.LiquidHelper
```

Enable the feature in OrchardCore admin: **Configuration → Features → Buzz Liquid Helper**

## Usage

Once enabled, a **Liquid** button appears in the admin toolbar. Click it to open the reference modal containing all registered filters, tags, and content field paths organised by category.

![Liquid Helper modal](docs/helper.png)

### Settings

Configure which sections appear in the modal and toggle the content type dev tools under **Configuration → Settings → Liquid Helper**.

![Liquid Helper settings](docs/settings.png)

### Including Content Fields

By default, content fields are not shown in the modal. To include a field:

1. Go to **Content Definition → Content Types → [Your Type]**
2. Edit the field you want to include
3. Check **"Include in Liquid Helper"**
4. Save

![Include in Liquid Helper checkbox on field settings](docs/check.png)

### Content Type Dev Tools

When enabled in settings, a **Generate Liquid** button appears on content type editor pages. Clicking it produces Liquid template output for that content type's fields.

![Generate Liquid button on content type editor](docs/export.png)

---

## Extending from Other Modules

Other modules can register their own items in the Liquid Helper modal without requiring changes to this module.

### Architecture

```
┌─────────────────────────────────────────────────────────────────────┐
│                      Buzz.OrchardCore.LiquidHelper                  │
│                                                                     │
│  ┌──────────────────────────┐    ┌────────────────────────────┐    │
│  │ ILiquidHelperItemProvider │◄───│ LiquidHelperDictionaryService│   │
│  │ (interface)               │    │                            │    │
│  └──────────────────────────┘    │ Collects all registered    │    │
│               ▲                  │ providers via DI           │    │
│               │                  └────────────────────────────┘    │
└───────────────│─────────────────────────────────────────────────────┘
                │
                │ implements
                │
┌───────────────┴─────────────────────────────────────────────────────┐
│                       Your Module                                   │
│                                                                     │
│  ┌──────────────────────────┐                                      │
│  │ YourLiquidHelperProvider  │  ──► queries your content items     │
│  │ : ILiquidHelperItemProvider│                                     │
│  └──────────────────────────┘                                      │
│                                                                     │
│  LiquidHelperStartup.cs (with [RequireFeatures]):                  │
│  services.AddScoped<ILiquidHelperItemProvider, YourProvider>();    │
└─────────────────────────────────────────────────────────────────────┘
```

### Step 1: Add Package Reference

```xml
<PackageReference Include="Buzz.OrchardCore.LiquidHelper" Version="1.0.0" />
```

### Step 2: Implement the Provider

Create a class that implements `ILiquidHelperItemProvider`:

```csharp
using Buzz.OrchardCore.LiquidHelper.Models;
using Buzz.OrchardCore.LiquidHelper.Services;
using OrchardCore.ContentManagement;
using OrchardCore.ContentManagement.Records;
using YesSql;

namespace Buzz.OrchardCore.Forms.Services;

public class FormsLiquidHelperProvider(ISession session) : ILiquidHelperItemProvider
{
    // Category name shown in the sidebar
    public string Category => "Forms";

    // Parent category for nesting (null for top-level)
    public string ParentCategory => "Content";

    // Sort order (lower = appears first)
    public int Order => 100;

    public async Task<IReadOnlyList<LiquidHelperItem>> GetItemsAsync()
    {
        var items = new List<LiquidHelperItem>();

        // Query your content items
        var forms = await session
            .Query<ContentItem, ContentItemIndex>()
            .Where(x => x.ContentType == "Form" && x.Published)
            .ListAsync();

        foreach (var form in forms)
        {
            var formName = form.DisplayText ?? form.ContentItemId;

            // Example: Add items for each form field
            // In reality, you'd enumerate fields from BagPart
            items.Add(new LiquidHelperItem
            {
                Name = "Email",
                DisplayName = "Email",
                Description = $"Email field from '{formName}'",
                Syntax = "{{ Request.Form[\"Email\"] }}",
                Category = "Forms",
                Subcategory = formName,    // Groups items under form name
                Badge = "Email",           // Badge text
                BadgeClass = "bg-primary", // Bootstrap badge class
            });
        }

        return items.AsReadOnly();
    }
}
```

### Step 3: Create Conditional Startup

Create a separate Startup class that only runs when LiquidHelper is enabled:

```csharp
using Buzz.OrchardCore.LiquidHelper.Services;
using Buzz.OrchardCore.Forms.Services;
using Microsoft.Extensions.DependencyInjection;
using OrchardCore.Modules;

namespace Buzz.OrchardCore.Forms;

[RequireFeatures("Buzz.OrchardCore.LiquidHelper")]
public sealed class LiquidHelperStartup : StartupBase
{
    public override void ConfigureServices(IServiceCollection services)
    {
        services.AddScoped<ILiquidHelperItemProvider, FormsLiquidHelperProvider>();
    }
}
```

The `[RequireFeatures]` attribute ensures:
- If LiquidHelper is **enabled**: Your provider is registered and items appear in the modal
- If LiquidHelper is **not enabled**: The Startup is skipped, your module works normally without errors

### Step 4: Recommended File Structure

```
/Buzz.OrchardCore.Forms
  ├── Manifest.cs
  ├── Startup.cs                          ← Main startup (always runs)
  ├── LiquidHelperStartup.cs              ← Only runs if LiquidHelper enabled
  └── Services/
        └── FormsLiquidHelperProvider.cs
```

### LiquidHelperItem Properties

| Property | Type | Description |
|----------|------|-------------|
| `Name` | string | Technical identifier |
| `DisplayName` | string | Human-readable name shown in the UI |
| `Description` | string | Description text |
| `Syntax` | string | The Liquid expression to copy/insert |
| `Category` | string | Top-level category (matches provider's Category) |
| `Subcategory` | string | Groups items within the category (e.g., form name) |
| `Badge` | string | Optional badge text (e.g., "Text", "Email") |
| `BadgeClass` | string | CSS class for badge (e.g., "bg-info", "bg-primary") |
| `Metadata` | IDictionary | Extensible key-value properties |

### Scoping Providers

By default, provider items appear on all admin pages. You can restrict items to specific admin pages using the `Scopes` property:

```csharp
public class FormsLiquidHelperProvider : ILiquidHelperItemProvider
{
    public string Category => "Forms";
    public string ParentCategory => null;
    public int Order => 100;

    // Only show on Workflow admin pages
    public IReadOnlyList<string> Scopes => new[] { "Workflow", "WorkflowType" };

    public async Task<IReadOnlyList<LiquidHelperItem>> GetItemsAsync() { ... }
}
```

**Scope Matching Rules:**
- Empty or null `Scopes` = items appear everywhere (global)
- Scope values are matched against the current controller name (case-insensitive)
- If any scope matches, the provider's items are included

#### Common OrchardCore Admin Scopes

| Scope | Module | Description |
|-------|--------|-------------|
| **Workflows** | | |
| `Workflow` | OrchardCore.Workflows | Workflow instance list/details |
| `WorkflowType` | OrchardCore.Workflows | Workflow type editor |
| `Activity` | OrchardCore.Workflows | Activity configuration |
| **Content** | | |
| `Admin` | OrchardCore.Contents | Content item list |
| `Item` | OrchardCore.Contents | Content item editor |
| **Content Definition** | | |
| `Admin` | OrchardCore.ContentTypes | Content type/part editor |
| **Templates** | | |
| `Template` | OrchardCore.Templates | Template editor |
| **Layers & Widgets** | | |
| `Admin` | OrchardCore.Layers | Layer list |
| `LayerRule` | OrchardCore.Layers | Layer rule editor |
| **Deployment** | | |
| `DeploymentPlan` | OrchardCore.Deployment | Deployment plan editor |
| `Step` | OrchardCore.Deployment | Deployment step editor |
| **Email** | | |
| `Admin` | OrchardCore.Email | Email settings/templates |
| **Queries** | | |
| `Admin` | OrchardCore.Queries | Query editor |
| **Taxonomies** | | |
| `Admin` | OrchardCore.Taxonomies | Taxonomy editor |
| `Tag` | OrchardCore.Taxonomies | Tag management |
| **Sitemaps** | | |
| `Sitemap` | OrchardCore.Sitemaps | Sitemap editor |
| `SitemapIndex` | OrchardCore.Sitemaps | Sitemap index editor |
| `Source` | OrchardCore.Sitemaps | Sitemap source editor |
| **Media** | | |
| `Admin` | OrchardCore.Media | Media library |
| `MediaProfiles` | OrchardCore.Media | Media profiles |
| **Search** | | |
| `Admin` | OrchardCore.Search.Lucene | Lucene index management |
| `Admin` | OrchardCore.Search.Elasticsearch | Elasticsearch management |
| **Users & Roles** | | |
| `Admin` | OrchardCore.Users | User management |
| `Admin` | OrchardCore.Roles | Role management |
| **Features** | | |
| `Admin` | OrchardCore.Features | Feature management |
| **Tenants** | | |
| `Admin` | OrchardCore.Tenants | Tenant management |

> **Note:** Some modules share the `Admin` controller name. Scoping to `Admin` will match all of them. For more precise targeting, combine with other scopes or use module-specific controllers where available.

#### Example: Forms Module Scoping

For a Forms module, you'd typically want helpers to appear only when editing workflows (where form field values are processed):

```csharp
// Forms helpers only appear on Workflow pages
public IReadOnlyList<string> Scopes => new[] { "Workflow", "WorkflowType", "Activity" };
```

#### Example: Global Provider

For helpers that should appear everywhere (e.g., general-purpose utilities), omit `Scopes` or return an empty list:

```csharp
// Appears on all admin pages (default behaviour)
public IReadOnlyList<string> Scopes => Array.Empty<string>();
```

### UI Result

With the above implementation, the modal sidebar would show extension categories as section headers with subcategories as nav items:

```
All

Filters
  String (12)
  Array (8)
  ...

Tags
  Control (5)
  Content (8)
  ...

Content
  Fields (24)

Forms                    ← Your extension category as a header
  Contact Form (2)       ← Subcategories as nav items
  Newsletter (1)
```

Clicking "Contact Form" displays just those items:

```
┌─────────────────────────────────────┐  ┌─────────────────────────────────────┐
│ Email                    [Email]    │  │ Message                [TextArea]   │
│ Email field from 'Contact Form'     │  │ Message field from 'Contact Form'  │
│ {{ Request.Form["Email"] }}         │  │ {{ Request.Form["Message"] }}       │
└─────────────────────────────────────┘  └─────────────────────────────────────┘
```

---

## Development

### Frontend (Assets)

The modal UI is a Vue 3 application written in TypeScript and bundled with [Vite](https://vite.dev/). Vue 3 is compiled **inside** the output bundle so it never exposes a global `window.Vue`, avoiding conflicts with OrchardCore's Vue 2 on pages where both are loaded (e.g. Forms).

This approach was inspired by the OrchardCore [`skrypt/media-gallery-vue3`](https://github.com/OrchardCMS/OrchardCore/tree/skrypt/media-gallery-vue3) branch, which uses the same pattern to run Vue 2 and Vue 3 side-by-side in the Media module.

Source files live in `src/Buzz.OrchardCore.LiquidHelper/Assets/src/`. Build output goes to `wwwroot/Scripts/`.

```bash
cd src/Buzz.OrchardCore.LiquidHelper/Assets

# Install dependencies (first time only)
npm install

# Build production (minified) + development bundles
npm run build

# Watch for changes during development (rebuilds on save)
npm run watch
```

This produces:
- `wwwroot/Scripts/liquid-helper.min.js` — production (minified)
- `wwwroot/Scripts/liquid-helper.js` — development (unminified, with source map)

> **Note:** `wwwroot/Scripts/liquid-helper.js` is a build output, not a hand-edited file. Always edit the TypeScript source in `Assets/src/` and rebuild.

### .NET

```bash
# Build the module
dotnet build

# Run the sample site
cd samples/Buzz.OrchardCore.LiquidHelper.Sample.Web
dotnet run

# Run tests
dotnet test
```

## License

MIT
