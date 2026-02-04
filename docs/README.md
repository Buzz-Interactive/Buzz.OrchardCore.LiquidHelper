# Global Liquid Helper — OrchardCore Module

An admin toolbar button that opens a searchable modal containing all available Liquid filters, tags, and content type field paths. Designed for OrchardCore 2.x template editors.

## Quick Start

This project builds as a standalone OrchardCore module (`BuzzInteractive.LiquidHelper`). Each phase below is independently executable — read the phase doc, implement it, check the boxes, and move on.

## Progress Tracker

### Phase 1: Scaffolding
- [ ] `.csproj` with OC 2.x package references
- [ ] `Manifest.cs` with module/feature metadata
- [ ] `Startup.cs` with DI registrations
- [ ] Project compiles against OC packages

### Phase 2: Navbar Button
- [ ] `LiquidHelperNavbarDisplayDriver` (DisplayDriver<Navbar>)
- [ ] `LiquidHelperNavbar.cshtml` Razor view
- [ ] `ResourceManagementOptionsConfiguration` for CSS/JS
- [ ] Button visible in admin toolbar

### Phase 3: Data Models
- [ ] `LiquidFilterInfo` / `LiquidTagInfo` C# models
- [ ] `ContentTypeFieldPath` model for content type paths
- [ ] `LiquidHelperApiResponse` wrapper model

### Phase 4: Field Settings (Per-Field Opt-In)
- [ ] `LiquidHelperFieldSettings` model (`bool IncludeInHelper`)
- [ ] `LiquidHelperFieldSettingsDriver` (ContentPartFieldDefinitionDisplayDriver)
- [ ] `LiquidHelperFieldSettings_Edit.cshtml` Razor view
- [ ] Checkbox appears in content type editor field settings

### Phase 5: Dictionary Service
- [ ] `liquid-manifest.json` static file with filters/tags
- [ ] `ILiquidHelperDictionaryService` interface
- [ ] `LiquidHelperDictionaryService` implementation
- [ ] Content type discovery via `IContentDefinitionManager`
- [ ] Field opt-in filtering via `LiquidHelperFieldSettings`

### Phase 6: Admin API Endpoint
- [ ] `LiquidHelperAdminController` with `[Admin]` attribute
- [ ] `/Admin/LiquidHelper/Dictionary` GET endpoint
- [ ] Authorized, returns JSON from dictionary service
- [ ] Anti-forgery token handling

### Phase 7: Vue.js Modal Application
- [ ] Vue 3 app scaffold (CDN, no build step)
- [ ] Search/filter UI
- [ ] Category tabs (Filters, Tags, Content Fields)
- [ ] Copy-to-clipboard for expressions
- [ ] Bootstrap 5 modal integration

### Phase 8: Focus Tracking
- [ ] Track last-focused editor element before modal opens
- [ ] Support Monaco editor instances
- [ ] Support plain textarea elements
- [ ] Support Trumbowyg rich-text editor

### Phase 9: Text Insertion
- [ ] Insert at cursor for Monaco (via `executeEdits` API)
- [ ] Insert at cursor for textarea (via `selectionStart`/`selectionEnd`)
- [ ] Insert at cursor for Trumbowyg (via `execCommand`)
- [ ] Clipboard fallback when insertion fails

### Phase 10: Context Selector
- [ ] Dropdown: Template / Workflow / Widget
- [ ] Expression format changes based on context
- [ ] Template: `{{ Model.ContentItem.Content.PartName.FieldName.Text }}`
- [ ] Workflow: `{{ ContentItem.Content.PartName.FieldName.Text }}`
- [ ] Widget: wraps with `{% assign %}`

### Phase 11: Polish
- [ ] CSS scoping / admin theme consistency
- [ ] Error handling for API failures
- [ ] Loading states
- [ ] Empty-state messaging
- [ ] Clipboard fallback UI feedback

## Key Decisions

| Decision | Choice | Rationale |
|---|---|---|
| Target OC version | 2.x (stable) | Production use |
| Namespace | `BuzzInteractive.LiquidHelper` | Own namespace, not OC |
| Data source (filters) | Static JSON manifest | Comprehensive, maintainable |
| Data source (fields) | `IContentDefinitionManager` | Dynamic, always current |
| Field visibility | Per-field opt-in checkbox | Mirrors Lucene pattern |
| UI framework | Vue.js 3 (CDN) | No build step needed |
| Modal | Bootstrap 5 | Already in OC admin |
| Editor support | Monaco, textarea, Trumbowyg | Covers all OC editors |

## File Structure (Target)

```
BuzzInteractive.LiquidHelper/
├── Manifest.cs
├── Startup.cs
├── BuzzInteractive.LiquidHelper.csproj
├── Controllers/
│   └── LiquidHelperAdminController.cs
├── Drivers/
│   ├── LiquidHelperNavbarDisplayDriver.cs
│   └── LiquidHelperFieldSettingsDriver.cs
├── Models/
│   ├── LiquidFilterInfo.cs
│   ├── LiquidTagInfo.cs
│   ├── ContentTypeFieldPath.cs
│   └── LiquidHelperFieldSettings.cs
├── Services/
│   ├── ILiquidHelperDictionaryService.cs
│   └── LiquidHelperDictionaryService.cs
├── ViewModels/
│   └── LiquidHelperFieldSettingsViewModel.cs
├── Views/
│   ├── LiquidHelperNavbar.cshtml
│   └── LiquidHelperFieldSettings_Edit.cshtml
├── wwwroot/
│   ├── Scripts/
│   │   └── liquid-helper.js          (Vue app)
│   ├── Styles/
│   │   └── liquid-helper.css
│   └── liquid-manifest.json          (filter/tag data)
└── ResourceManagementOptionsConfiguration.cs
```
