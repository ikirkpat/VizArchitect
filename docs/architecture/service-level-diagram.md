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
        SystemFolder[("System folder\nsystem.json + components/ + build-units/ + external-systems/")]
        CodeLocations[("Machine code location settings\ncode-locations.json")]
    end

    DesktopApp -->|"local file I/O: read on Open, write on Save"| SystemFolder
    DesktopApp -->|"local file I/O: read on Open, write right away"| CodeLocations
```

**Caveats baked into this diagram:**
- Everything runs in one process on the user's own machine. There's no server, no network call, and no shared database: both data stores are plain files on local disk, read and written through the `VizArchitect.Core` module.
- Each user has their own machine code location settings file in their app-data folder; it's never shared. A system folder can be shared between people (through git, a file share, a zip), but that happens outside the app.
- The app isn't packaged or run by any CI pipeline yet; it's run from source.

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
