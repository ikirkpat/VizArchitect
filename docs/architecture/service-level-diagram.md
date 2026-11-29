# Service-Level Diagram

Two diagrams, split for readability: internal services and data stores first, then external
system integrations. Dashed arrows are non-HTTP or lower-frequency relationships. See
[Services](services.md) and [External Dependencies](external-dependencies.md) for detail behind
each node, and [Open Questions](open-questions.md) for caveats called out inline below.

## Internal Services & Data Stores

```mermaid
flowchart TB
    subgraph Clients["Clients"]
        DesktopApp["VizArchitect.App.Desktop\n(Avalonia desktop app)"]
    end

    subgraph Stores["Data Stores"]
        SystemFolder[("System folder\nsystem.json + components/ + build-units/ + code/ + external-packages/ + external-systems/")]
        CodeLocations[("Machine code location settings\ncode-locations.json")]
        UserCode[("The user's code\n.csproj + .cs, read only")]
        DotNetSdk[(".NET SDK\nfound by MSBuildWorkspace")]
    end

    DesktopApp -->|"local file I/O: read on Open, write on Save"| SystemFolder
    DesktopApp -->|"local file I/O: read on Open, write right away"| CodeLocations
    DesktopApp -->|"local file I/O: read only, on Generate / Refresh"| UserCode
    DesktopApp -.->|"MSBuild evaluates projects"| DotNetSdk
```

**Caveats baked into this diagram:**
- Everything runs in one process on the user's own machine. There's no server, no network call, and no shared database: both data stores are plain files on local disk, read and written through the `VizArchitect.Core` module.
- Each user has their own machine code location settings file in their app-data folder; it's never shared. A system folder can be shared between people (through git, a file share, a zip), but that happens outside the app.
- The app isn't packaged or run by any CI pipeline yet; it's run from source.
- The app reads the user's code only when they generate or refresh a build unit, through the C# adapter (`VizArchitect.CodePort.Net`); it never writes it. Reading needs the .NET SDK installed and the project restored.

## External System Integrations

```mermaid
flowchart LR
```

**Caveats baked into this diagram:**
- None drawn: the desktop app talks to no external systems. Its only outside dependencies are NuGet packages built into it (Avalonia, CommunityToolkit.Mvvm, MSAGL).

## Relationship Reference

| From | To | Mechanism | Notes |
|---|---|---|---|
| VizArchitect.App.Desktop | System folder | Local file I/O (JSON) | `JsonSystemFolderStore` in `VizArchitect.Core`; folder picked by the user |
| VizArchitect.App.Desktop | Machine code location settings | Local file I/O (JSON) | `JsonCodeLocationSettings` in `VizArchitect.Core`; path built in `App.axaml.cs` |
| VizArchitect.App.Desktop | The user's code | Local file I/O (read only) | `CSharpCodeAdapter` in `VizArchitect.CodePort.Net`, called by Core's `CodeGeneration`; path = code location + code path |
| VizArchitect.App.Desktop | .NET SDK | MSBuild in its own build host process (`MSBuildWorkspace`) | Found on the machine; missing SDK or unrestored project → the build unit's "code not found" reason |
