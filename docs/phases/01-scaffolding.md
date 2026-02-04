# Phase 1: Project Scaffolding

## Goal
Create the full solution structure matching the Buzz.OrchardCore convention: module project, sample web host, shared build props, and solution file. Everything should compile and the sample site should boot.

## Checklist
- [ ] Create solution root files: `Common.props`, `NuGet.config`, `.gitignore`
- [ ] Create `src/Directory.Build.props` and `src/Directory.Build.targets`
- [ ] Create `src/Buzz.OrchardCore.LiquidHelper/Buzz.OrchardCore.LiquidHelper.csproj`
- [ ] Create `src/Buzz.OrchardCore.LiquidHelper/Manifest.cs`
- [ ] Create `src/Buzz.OrchardCore.LiquidHelper/Startup.cs`
- [ ] Create folder structure (`Controllers/`, `DisplayDrivers/`, `Models/`, `Services/`, `Views/`, `ViewModels/`, `wwwroot/Scripts/`, `wwwroot/Styles/`)
- [ ] Create `samples/Directory.Build.props` and `samples/Directory.Build.targets`
- [ ] Create `samples/Buzz.OrchardCore.LiquidHelper.Sample.Web/` host project
- [ ] Create `tests/Directory.Build.props`
- [ ] Create `Buzz.OrchardCore.LiquidHelper.sln` with solution folders
- [ ] Create `.vscode/launch.json` and `.vscode/tasks.json`
- [ ] `dotnet build` succeeds
- [ ] Sample site boots with `dotnet run`

## Depends On
- None — this is the starting point.

## Reference
Modelled on `Buzz.OrchardCore.Events` — see that repo for a working example of this exact structure.

## Files to Create

### 1. `Common.props`

```xml
<Project>
    <PropertyGroup>
        <TreatWarningsAsErrors>true</TreatWarningsAsErrors>
        <WarningsNotAsErrors>612,618</WarningsNotAsErrors>
        <GenerateDocumentationFile>true</GenerateDocumentationFile>
        <NoWarn>$(NoWarn);CS1591</NoWarn>
    </PropertyGroup>

    <PropertyGroup>
        <AspNetCorePackagesVersion>8.0</AspNetCorePackagesVersion>
        <OrchardCoreVersion>2.2.1</OrchardCoreVersion>
    </PropertyGroup>
</Project>
```

### 2. `NuGet.config`

```xml
<?xml version="1.0" encoding="utf-8"?>
<configuration>
    <packageSources>
        <add key="NuGet" value="https://api.nuget.org/v3/index.json"/>
        <add key="CloudSmith" value="https://nuget.cloudsmith.io/orchardcore/preview/v3/index.json" />
        <add key="BuzzNuGet" value="https://pkgs.dev.azure.com/buzzinteractiveteam/_packaging/Buzz%40Local/nuget/v3/index.json" />
    </packageSources>
</configuration>
```

### 3. `src/Directory.Build.props`

```xml
<Project>
    <PropertyGroup>
        <AspNetCoreTargetFramework>net8.0</AspNetCoreTargetFramework>
    </PropertyGroup>

    <Import Project="../Common.props"/>
</Project>
```

### 4. `src/Directory.Build.targets`

```xml
<Project>
    <ItemGroup>
        <PackageReference Update="OrchardCore.Admin" Version="$(OrchardCoreVersion)" />
        <PackageReference Update="OrchardCore.Admin.Abstractions" Version="$(OrchardCoreVersion)" />
        <PackageReference Update="OrchardCore.ContentManagement" Version="$(OrchardCoreVersion)" />
        <PackageReference Update="OrchardCore.ContentManagement.Display" Version="$(OrchardCoreVersion)" />
        <PackageReference Update="OrchardCore.ContentTypes.Abstractions" Version="$(OrchardCoreVersion)" />
        <PackageReference Update="OrchardCore.DisplayManagement" Version="$(OrchardCoreVersion)" />
        <PackageReference Update="OrchardCore.Module.Targets" Version="$(OrchardCoreVersion)" />
        <PackageReference Update="OrchardCore.Navigation.Core" Version="$(OrchardCoreVersion)" />
        <PackageReference Update="OrchardCore.ResourceManagement" Version="$(OrchardCoreVersion)" />
    </ItemGroup>
</Project>
```

### 5. `src/Buzz.OrchardCore.LiquidHelper/Buzz.OrchardCore.LiquidHelper.csproj`

```xml
<Project Sdk="Microsoft.NET.Sdk.Razor">

  <PropertyGroup>
    <TargetFramework>$(AspNetCoreTargetFramework)</TargetFramework>
    <AddRazorSupportForMvc>true</AddRazorSupportForMvc>
    <Nullable>disable</Nullable>
  </PropertyGroup>

  <PropertyGroup>
    <PackageId>Buzz.OrchardCore.LiquidHelper</PackageId>
    <Authors>Buzz Interactive</Authors>
    <Description>Provides a searchable Liquid reference modal in the admin toolbar.</Description>
    <PackageTags>orchardcore;liquid;helper;reference</PackageTags>
  </PropertyGroup>

  <ItemGroup>
    <FrameworkReference Include="Microsoft.AspNetCore.App" />
  </ItemGroup>

  <ItemGroup>
    <PackageReference Include="OrchardCore.Module.Targets" Version="$(OrchardCoreVersion)" />
    <PackageReference Include="OrchardCore.Admin" Version="$(OrchardCoreVersion)" />
    <PackageReference Include="OrchardCore.ContentManagement" Version="$(OrchardCoreVersion)" />
    <PackageReference Include="OrchardCore.ContentTypes.Abstractions" Version="$(OrchardCoreVersion)" />
    <PackageReference Include="OrchardCore.DisplayManagement" Version="$(OrchardCoreVersion)" />
    <PackageReference Include="OrchardCore.Navigation.Core" Version="$(OrchardCoreVersion)" />
    <PackageReference Include="OrchardCore.ResourceManagement" Version="$(OrchardCoreVersion)" />
  </ItemGroup>

</Project>
```

### 6. `src/Buzz.OrchardCore.LiquidHelper/Manifest.cs`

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

### 7. `src/Buzz.OrchardCore.LiquidHelper/Startup.cs`

```csharp
using Microsoft.Extensions.DependencyInjection;
using OrchardCore.Modules;

namespace Buzz.OrchardCore.LiquidHelper;

public sealed class Startup : StartupBase
{
    public override void ConfigureServices(IServiceCollection services)
    {
        // Registrations will be added in subsequent phases:
        // Phase 2: Navbar display driver, resource manifest
        // Phase 4: Field settings display driver
        // Phase 5: Dictionary service
    }
}
```

### 8. `samples/Directory.Build.props`

```xml
<Project>
    <PropertyGroup>
        <AspNetCoreTargetFramework>net8.0</AspNetCoreTargetFramework>
    </PropertyGroup>

    <Import Project="../Common.props"/>
</Project>
```

### 9. `samples/Directory.Build.targets`

```xml
<Project>
    <ItemGroup>
        <PackageReference Update="OrchardCore.Application.Cms.Targets" Version="$(OrchardCoreVersion)" />
        <PackageReference Update="OrchardCore.Logging.NLog" Version="$(OrchardCoreVersion)" />
    </ItemGroup>
</Project>
```

### 10. `samples/Buzz.OrchardCore.LiquidHelper.Sample.Web/Buzz.OrchardCore.LiquidHelper.Sample.Web.csproj`

```xml
<Project Sdk="Microsoft.NET.Sdk.Web">
  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
    <TieredCompilation>true</TieredCompilation>
    <AspNetCoreHostingModel>InProcess</AspNetCoreHostingModel>
    <IsPackable>false</IsPackable>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="OrchardCore.Logging.NLog" Version="$(OrchardCoreVersion)" />
    <PackageReference Include="OrchardCore.Application.Cms.Targets" Version="$(OrchardCoreVersion)" />
  </ItemGroup>

  <ItemGroup>
    <ProjectReference Include="..\..\src\Buzz.OrchardCore.LiquidHelper\Buzz.OrchardCore.LiquidHelper.csproj" />
  </ItemGroup>
</Project>
```

### 11. `samples/Buzz.OrchardCore.LiquidHelper.Sample.Web/Program.cs`

```csharp
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Hosting;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOrchardCms();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
}

app.UseStaticFiles();
app.UseOrchardCore();

app.Run();
```

### 12. `samples/Buzz.OrchardCore.LiquidHelper.Sample.Web/appsettings.json`

```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Warning"
    }
  }
}
```

### 13. `samples/Buzz.OrchardCore.LiquidHelper.Sample.Web/Properties/launchSettings.json`

```json
{
  "profiles": {
    "Buzz.OrchardCore.LiquidHelper.Sample.Web": {
      "commandName": "Project",
      "launchBrowser": true,
      "environmentVariables": {
        "ASPNETCORE_ENVIRONMENT": "Development"
      },
      "applicationUrl": "https://localhost:5001;http://localhost:5000"
    }
  }
}
```

### 14. `tests/Directory.Build.props`

```xml
<Project>
    <PropertyGroup>
        <AspNetCoreTargetFramework>net8.0</AspNetCoreTargetFramework>
    </PropertyGroup>

    <Import Project="../Common.props"/>
</Project>
```

### 15. `.vscode/launch.json`

```json
{
    "version": "0.2.0",
    "configurations": [
        {
            "name": "Sample Web",
            "type": "coreclr",
            "request": "launch",
            "program": "${workspaceFolder}/samples/Buzz.OrchardCore.LiquidHelper.Sample.Web/bin/Debug/net8.0/Buzz.OrchardCore.LiquidHelper.Sample.Web.dll",
            "args": [],
            "cwd": "${workspaceFolder}/samples/Buzz.OrchardCore.LiquidHelper.Sample.Web",
            "stopAtEntry": false,
            "env": {
                "ASPNETCORE_ENVIRONMENT": "Development"
            }
        }
    ]
}
```

### 16. `.vscode/tasks.json`

```json
{
    "version": "2.0.0",
    "tasks": [
        {
            "label": "build",
            "command": "dotnet",
            "type": "process",
            "args": ["build", "${workspaceFolder}/Buzz.OrchardCore.LiquidHelper.sln"],
            "problemMatcher": "$msCompile"
        }
    ]
}
```

### 17. `Buzz.OrchardCore.LiquidHelper.sln`

Create via CLI:
```bash
dotnet new sln -n Buzz.OrchardCore.LiquidHelper
dotnet sln add src/Buzz.OrchardCore.LiquidHelper/Buzz.OrchardCore.LiquidHelper.csproj --solution-folder src
dotnet sln add samples/Buzz.OrchardCore.LiquidHelper.Sample.Web/Buzz.OrchardCore.LiquidHelper.Sample.Web.csproj --solution-folder samples
# Tests project added in Phase 12
```

### 18. Folder Structure

```
src/Buzz.OrchardCore.LiquidHelper/
├── Controllers/
├── DisplayDrivers/
├── Models/
├── Services/
├── ViewModels/
├── Views/
├── wwwroot/
│   ├── Scripts/
│   └── Styles/
├── Buzz.OrchardCore.LiquidHelper.csproj
├── Manifest.cs
└── Startup.cs
```

## Verification

```bash
dotnet build Buzz.OrchardCore.LiquidHelper.sln
dotnet run --project samples/Buzz.OrchardCore.LiquidHelper.Sample.Web
```

The solution should compile cleanly. The sample site should boot and show the OC setup screen.

## Dependencies on Other Phases
- **Blocks**: All other phases depend on this.
