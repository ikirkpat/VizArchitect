# External Package

An external package is code a [Build Unit](build-unit.md) uses that the open [System](system.md)
doesn't own, such as a NuGet or Node package or one of the platform's own libraries (like
`System.Console`, or for TypeScript the language's, the browser's and Node's built-ins). There's one per package and version. The
[Language Adapter](../adapters/language-adapter.md) finds it while generating a build unit, and
keeps only the [types](code/type.md) and [members](code/member.md) the system's code touches,
with their types and [namespaces](code/namespace.md); nothing else in the package is read. It's
part of the system's [Actual State](actual-state.md), and is shown in gray on a build unit's map,
at the far end of the "calls", "inherits" and "implements"
[Integrations](../integration/integration.md) that reach into it. Platform libraries are hidden
unless the user turns on View → Show Platform Libraries. An architect or agent can put it in a
[Package Group](package-group.md), which the map shows as one box.

**Also known as:** "external box" in the product notes (Q47). "Package" for short.

**Rules:**
- An external package comes only from the code; it can't be added, changed or removed by hand
  outside a plan. A plan can add, change or remove one, with the types and members of it the code
  will touch.
- A Node package's version is the one installed.
- Every one has the "referrer" source point and the "referenced" and "package" target points
  automatically. They're used only when links roll up: "references" lines from code items, and
  "package reference" lines from build units whose code uses it. No saved link ends at one, so a
  "package reference" line into it never warns.
- There's one external package per name and version; two build units using the same package at
  the same version share it.
- It holds only the types and members the system's code touches, and the namespaces holding them.
- A package is in at most one package group. Membership is by the package's name, so every
  version of it is in the same group.
- Putting it in a package group, or taking it out, is allowed with or without a plan open; it
  doesn't change the package.
- When a refresh finds the code no longer uses it, it leaves its group.
- A project the code refers to that sits outside the system's code location is shown as an
  external package too, with the version "local".
- Platform libraries are hidden on the map, with their links, unless View → Show Platform
  Libraries is on.
- External packages are drawn gray, like external systems, because the system doesn't own them.
  The color isn't saved.
- External packages are part of the actual state, and generating them is unsaved work until the
  next File → Save in the desktop app; the command-line app saves it straight away.
- It's a code artifact: saved in the system folder or in this machine's code artifacts folder, as
  the system's code artifacts storage says.
- While a plan is open, one the plan changes keeps its gray fill and takes a green, yellow or red
  border.
- A plan can move code items into and out of an external package, as with a build unit's code,
  even when the moved code uses the system's own code.
- It can be placed in a region, outside or in a plan. It stays gray, and everything inside it is
  implicitly in the region too and can't be placed in another. The placement is saved with the system,
  even when code artifacts are kept on each machine only. Placement is by the package's name, so every
  version of it is in the same region.

**Watch out:** "external" means two things. An [External System](external-system.md) is a system in
the world view that the user adds by hand; an external package is outside code a build unit uses,
found in the code. Other build units of the same system are owned, so they're never external
packages, even though the request calls them "external build units". The product notes describe an
external box as a build unit with no contents (Q47); here it starts closed and, once expanded,
holds the touched types and members, each closed until it's expanded too.

**In code:**

- **Domain** — `ExternalPackage` (`src/Core/VizArchitect.Core/Systems/ExternalPackage.cs`), with
  `IsPlatform` for platform libraries; gathered during a run by `RunPackages`
  (`src/Core/VizArchitect.Core/Generating/RunPackages.cs`). The C# adapter works out which package
  an assembly came from in `PackageLocation`
  (`src/Adapters/VizArchitect.CodePort.Net/PackageLocation.cs`) and reports it as
  `CodePackageInfo` (`src/Core/VizArchitect.CodePort/CodePackageInfo.cs`).
- **Data** — one `external-packages/<name>@<version>.json` file per package in the system folder, or
  in this machine's code artifacts folder
  (`ExternalPackageFileDocument`,
  `src/Core/VizArchitect.Core/Storage/ExternalPackageFileDocument.cs`), written by
  `JsonSystemFolderStore` (`src/Core/VizArchitect.Core/Storage/JsonSystemFolderStore.cs`).
- **UI** — a gray box on a code level of the map (`CodeLevelViewModel`,
  `src/Apps/VizArchitect.App.Desktop/ViewModels/CodeLevelViewModel.cs`); platform libraries are
  shown with View → Show Platform Libraries (`WindowText`,
  `src/Apps/VizArchitect.App.Desktop/Text/WindowText.cs`), filtered in `CodeMapBuilder`
  (`src/Core/VizArchitect.Core/CodeMaps/CodeMapBuilder.cs`).
- **API** — `ExternalPackageDto` (`src/Core/VizArchitect.Core.Api/ExternalPackageDto.cs`).

**Related:**

- **is part of** [Actual State](actual-state.md)
- **is saved by** [Code Artifacts Storage](../storage/code-artifacts-storage.md)
- **is used by** [Build Unit](build-unit.md) — the build units whose code touches it
- **has many** [Namespace](code/namespace.md) — the ones holding touched types
- **has many** [Type](code/type.md) — only the touched ones
- **has many** [Source Integration Point](../integration/source-integration-point.md) — referrer,
  automatically
- **has many** [Target Integration Point](../integration/target-integration-point.md) —
  referenced and package, automatically
- **is found by** [Language Adapter](../adapters/language-adapter.md)
- **is part of** [Plan](../planning/plan.md) — when added in a plan
- **is changed by** [Plan Change](../planning/plan-change.md)
- **is shown in** [Method Flow](code/flow/method-flow.md) — its members are leaves
- **can be in** [Package Group](package-group.md) — at most one, by name
- **can be drawn in** [Folded Box](code/folded-box.md) — when it's open and part of a run of open boxes that each show only the next
- **can be placed in** [Region](region.md) — at most one

**Sources:** [Request 033](../../../specs/033-architectural-shape-regions/request.md), [Request 032](../../../specs/032-machine-only-generated-code/request.md), [Request 012](../../../specs/012-plans-on-the-map/request.md), [Request 007](../../../specs/007-build-unit-code-map/request.md),
[Product discovery](../../product/discovery/general.md),
`src/Core/VizArchitect.Core/Systems/ExternalPackage.cs`,
`src/Core/VizArchitect.Core/Generating/RunPackages.cs`,
`src/Adapters/VizArchitect.CodePort.Net/PackageLocation.cs`,
`src/Core/VizArchitect.Core/Storage/ExternalPackageFileDocument.cs`,
`src/Core/VizArchitect.Core/CodeMaps/CodeMapBuilder.cs`,
`src/Apps/VizArchitect.App.Desktop/Text/WindowText.cs`
