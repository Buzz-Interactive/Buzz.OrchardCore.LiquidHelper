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

Once enabled, a **Liquid** button appears in the admin toolbar. Click it to open the reference modal.

### Context Modes

The modal supports three context modes:

| Mode | Output | Use Case |
|------|--------|----------|
| Template | `{{ Model.ContentItem.Content.Part.Field.Text }}` | Razor/Liquid templates |
| Workflow | `{{ ContentItem.Content.Part.Field.Text }}` | Workflow expressions |
| Widget | `{% assign value = Model.ContentItem... %}` | Widget templates |

### Including Content Fields

By default, content fields are not shown. To include a field:

1. Go to **Content Definition → Content Types → [Your Type]**
2. Edit the field you want to include
3. Check **"Include in Liquid Helper"**
4. Save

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

### Building

```bash
dotnet build
```

### Running the Sample

```bash
cd samples/Buzz.OrchardCore.LiquidHelper.Sample.Web
dotnet run
```

### Running Tests

```bash
dotnet test
```

## License

MIT
