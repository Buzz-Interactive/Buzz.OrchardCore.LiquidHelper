# Global Liquid Helper — OrchardCore Module

An admin toolbar button that opens a searchable modal containing all available Liquid filters, tags, and content type field paths. Designed for OrchardCore 2.x template editors.

## Quick Start

This project builds as a standalone OrchardCore module (`Buzz.OrchardCore.LiquidHelper`). Each phase below is independently executable — read the phase doc, implement it, check the boxes, and move on.

The `samples/` folder contains a host web app for local development/testing. The `tests/` folder contains xunit tests.

## Progress Tracker

### Phase 1: Scaffolding
- [x] Solution structure: `src/`, `samples/`, `tests/`
- [x] `Common.props`, `NuGet.config`, `Directory.Build.props/targets`
- [x] `.sln` file with solution folders
- [x] `src/Buzz.OrchardCore.LiquidHelper/Buzz.OrchardCore.LiquidHelper.csproj`
- [x] `Manifest.cs` with module/feature metadata
- [x] `Startup.cs` with DI registrations
- [x] `samples/Buzz.OrchardCore.LiquidHelper.Sample.Web/` host project
- [x] Project compiles and sample site boots

### Phase 2: Navbar Button
- [ ] `LiquidHelperNavbarDisplayDriver` (DisplayDriver<Navbar>)
- [ ] `LiquidHelperNavbar.cshtml` Razor view
- [ ] `ResourceManifest.cs` for CSS/JS
- [ ] Button visible in admin toolbar

### Phase 3: Data Models
- [ ] `LiquidFilterInfo` / `LiquidTagInfo` C# models
- [ ] `ContentTypeFieldPath` model for content type paths
- [ ] `LiquidHelperApiResponse` wrapper model

### Phase 4: Field Settings (Per-Field Opt-In)
- [ ] `LiquidHelperFieldSettings` model (`bool IncludeInHelper`)
- [ ] `LiquidHelperFieldSettingsDisplayDriver` (ContentPartFieldDefinitionDisplayDriver)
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

### Phase 12: Tests
- [ ] Test project scaffolding (`tests/Buzz.OrchardCore.LiquidHelper.Tests/`)
- [ ] `LiquidHelperDictionaryService` unit tests
- [ ] `LiquidHelperFieldSettings` round-trip tests
- [ ] Field type property mapping tests
- [ ] API response shape tests

## Key Decisions

| Decision | Choice | Rationale |
|---|---|---|
| Target OC version | 2.x (stable) | Production use |
| Namespace | `Buzz.OrchardCore.LiquidHelper` | Matches Buzz convention |
| Data source (filters) | Static JSON manifest | Comprehensive, maintainable |
| Data source (fields) | `IContentDefinitionManager` | Dynamic, always current |
| Field visibility | Per-field opt-in checkbox | Mirrors Lucene pattern |
| UI framework | Vue.js 3 (CDN) | No build step needed |
| Modal | Bootstrap 5 | Already in OC admin |
| Editor support | Monaco, textarea, Trumbowyg | Covers all OC editors |
| Test framework | xunit + NSubstitute + FluentAssertions | Matches Buzz convention |

## Repository Structure

```
Buzz.OrchardCore.LiquidHelper/
├── .vscode/
│   ├── launch.json
│   └── tasks.json
├── Common.props
├── NuGet.config
├── Buzz.OrchardCore.LiquidHelper.sln
├── README.md
├── docs/                                    (build documentation)
├── src/
│   ├── Directory.Build.props
│   ├── Directory.Build.targets
│   └── Buzz.OrchardCore.LiquidHelper/
│       ├── Manifest.cs
│       ├── Startup.cs
│       ├── ResourceManifest.cs
│       ├── Buzz.OrchardCore.LiquidHelper.csproj
│       ├── Controllers/
│       │   └── LiquidHelperAdminController.cs
│       ├── DisplayDrivers/
│       │   ├── LiquidHelperNavbarDisplayDriver.cs
│       │   └── LiquidHelperFieldSettingsDisplayDriver.cs
│       ├── Models/
│       │   ├── LiquidFilterInfo.cs
│       │   ├── LiquidTagInfo.cs
│       │   ├── ContentTypeFieldPath.cs
│       │   └── LiquidHelperFieldSettings.cs
│       ├── Services/
│       │   ├── ILiquidHelperDictionaryService.cs
│       │   └── LiquidHelperDictionaryService.cs
│       ├── ViewModels/
│       │   └── LiquidHelperFieldSettingsViewModel.cs
│       ├── Views/
│       │   ├── LiquidHelperNavbar.cshtml
│       │   └── LiquidHelperFieldSettings_Edit.cshtml
│       └── wwwroot/
│           ├── Scripts/
│           │   └── liquid-helper.js
│           ├── Styles/
│           │   └── liquid-helper.css
│           └── liquid-manifest.json
├── samples/
│   ├── Directory.Build.props
│   ├── Directory.Build.targets
│   └── Buzz.OrchardCore.LiquidHelper.Sample.Web/
│       ├── Buzz.OrchardCore.LiquidHelper.Sample.Web.csproj
│       ├── Program.cs
│       ├── Startup.cs
│       ├── appsettings.json
│       ├── appsettings.Development.json
│       └── Properties/
│           └── launchSettings.json
└── tests/
    ├── Directory.Build.props
    └── Buzz.OrchardCore.LiquidHelper.Tests/
        ├── Buzz.OrchardCore.LiquidHelper.Tests.csproj
        ├── Services/
        │   └── LiquidHelperDictionaryServiceTests.cs
        └── Fixtures/
            └── ContentDefinitionFixture.cs
```
