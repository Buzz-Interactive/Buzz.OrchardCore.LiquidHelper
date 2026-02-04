# Phase 1: Project Scaffolding

## Goal
Create a compilable OrchardCore 2.x module project with the correct structure, package references, manifest, and empty startup.

## Checklist
- [ ] Create `BuzzInteractive.LiquidHelper.csproj`
- [ ] Create `Manifest.cs`
- [ ] Create `Startup.cs` (empty, but wired)
- [ ] Create folder structure (`Controllers/`, `Drivers/`, `Models/`, `Services/`, `Views/`, `ViewModels/`, `wwwroot/Scripts/`, `wwwroot/Styles/`)
- [ ] Verify project compiles

## Files to Create

### 1. `BuzzInteractive.LiquidHelper.csproj`

```xml
<Project Sdk="Microsoft.NET.Sdk.Razor">

  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
    <AddRazorSupportForMvc>true</AddRazorSupportForMvc>
    <RootNamespace>BuzzInteractive.LiquidHelper</RootNamespace>
  </PropertyGroup>

  <ItemGroup>
    <FrameworkReference Include="Microsoft.AspNetCore.App" />
  </ItemGroup>

  <ItemGroup>
    <PackageReference Include="OrchardCore.Module.Targets" Version="2.1.0" />
    <PackageReference Include="OrchardCore.ContentManagement" Version="2.1.0" />
    <PackageReference Include="OrchardCore.ContentTypes.Abstractions" Version="2.1.0" />
    <PackageReference Include="OrchardCore.Admin.Abstractions" Version="2.1.0" />
    <PackageReference Include="OrchardCore.DisplayManagement" Version="2.1.0" />
    <PackageReference Include="OrchardCore.ResourceManagement" Version="2.1.0" />
    <PackageReference Include="OrchardCore.Navigation.Core" Version="2.1.0" />
  </ItemGroup>

</Project>
```

> **Note**: Verify exact package versions match your OC installation. Use `2.1.0` or whichever 2.x stable you're targeting. `OrchardCore.Module.Targets` is the key package that makes this a proper OC module.

### 2. `Manifest.cs`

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

### 3. `Startup.cs`

```csharp
using Microsoft.Extensions.DependencyInjection;
using OrchardCore.Modules;

namespace BuzzInteractive.LiquidHelper;

public sealed class Startup : StartupBase
{
    public override void ConfigureServices(IServiceCollection services)
    {
        // Registrations will be added in subsequent phases:
        // - Phase 2: Navbar display driver, resource manifest
        // - Phase 4: Field settings display driver
        // - Phase 5: Dictionary service
    }
}
```

### 4. Folder Structure

```
BuzzInteractive.LiquidHelper/
├── Controllers/
├── Drivers/
├── Models/
├── Services/
├── ViewModels/
├── Views/
├── wwwroot/
│   ├── Scripts/
│   └── Styles/
├── BuzzInteractive.LiquidHelper.csproj
├── Manifest.cs
└── Startup.cs
```

## Verification

```bash
dotnet restore
dotnet build
```

The project should compile cleanly with no errors. It won't do anything yet — that comes in Phase 2.

## Dependencies on Other Phases
- **None** — this is the starting point.
- **Blocks**: All other phases depend on this.
