# VizArchitect.Core Development Conventions

Applies on top of [Code Style](../../conventions/code-style.md), [C# Code
Style](../../conventions/csharp-code-style.md) and [Service
Architecture](../../conventions/service-architecture.md) — those still govern general C# style and
the rules for adding projects. This doc covers what's specific to `VizArchitect.Core`
(`src/Core/VizArchitect.Core`), the product logic shared by every front end: systems, their
components and the components' build units, the domain rules they must follow, unsaved work held
until File → Save, reading and writing the system folder, and this machine's code location settings.
It has no screen code; `VizArchitect.App.Desktop` is its only front end today. Why it's a separate
module is in [design note D4](../../product/design-notes.md#d4-vizarchitectcore-module) and
[decision
D1](../../../specs/001-initialize-system-components/architecture/decisions/projects-to-create/question.md).

The project file (`VizArchitect.Core.csproj`) is empty: .NET 10, nullable and implicit usings come
from the repo's `Directory.Build.props`, and it references no NuGet packages. JSON is done with the
built-in `System.Text.Json`.

## Project layout

- **`Systems/`** — the domain model: `SoftwareSystem`, `Component`, `BuildUnit`, `CodePath`,
  `ItemId`, `ItemName`, and `DomainRuleException`. Every domain rule lives here. Depends on nothing
  else in the module.
- **`Editing/`** — the open system and its unsaved work. `SystemSessions` starts or opens a system
  and hands back an `OpenSystem`; `OpenSystem` holds the system with every change applied plus the
  list of pending changes, and saves them. `ISystemChange` is here too, and
  `SystemChangedEventArgs`, which `OpenSystem.Changed` raises with the change just applied.
- **`Editing/Changes/`** — one class per kind of change (`AddComponentChange`,
  `EditComponentChange`, `RemoveComponentChange`, `AddBuildUnitChange`, `EditBuildUnitChange`,
  `RemoveBuildUnitChange`, `EditSystemDetailsChange`, `SetSharedCodeLocationChange`,
  `CreateSystemChange`).
- **`Storage/`** — the system folder on disk. `ISystemFolderStore` is the port;
  `JsonSystemFolderStore` is the only implementation. `ItemRef` names one item file (the system's, a
  component's, or a build unit's) that a save writes or deletes; changes in `Editing/` use it, and
  `Storage/` depends on nothing in `Editing/`. `SystemFileDocument`, `ComponentFileDocument` and
  `BuildUnitFileDocument` are the file shapes, `FolderCheck` says whether a folder can take a new
  system, `SystemFolderException` reports a folder that can't be read, and `SafeFileWriter` writes
  files safely.
- **`Settings/`** — this machine's own code location settings, kept outside every system folder.
  `ICodeLocationSettings` is the port; `JsonCodeLocationSettings` is the only implementation.

Front ends work through `SystemSessions` and `OpenSystem`, and read the system through
`OpenSystem.System`. The app picks the store and settings implementations once, when it starts,
and hands them to `SystemSessions`; tests hand in fakes instead.

## Every change goes through `OpenSystem.Apply` as an `ISystemChange`

Nothing writes to the system folder until File → Save. So a front end never changes a
`SoftwareSystem` directly. It makes an `ISystemChange` and passes it to `OpenSystem.Apply`, which
applies it to the in-memory system, adds it to `PendingChanges`, and raises `Changed` with a
`SystemChangedEventArgs` whose `Change` is that change (`Editing/OpenSystem.cs`). Why: the design keeps a list of pending changes so a save writes only
the files those changes touch
([decision D3](../../../specs/001-initialize-system-components/architecture/decisions/unsaved-work-model/question.md)).

Each change class does two things:

- `ApplyTo(SoftwareSystem)` calls one `SoftwareSystem` method.
- `FilesToWrite` and `FilesToDelete` name the item files (`ItemRef.TheSystem` or
  `ItemRef.ForComponent(id)`) the next save must write or delete.

```csharp
public sealed class RemoveComponentChange : ISystemChange
{
  ...
  public RemoveComponentChange(ItemId id)
  {
    this.id = id;
    FilesToDelete = new[] { ItemRef.ForComponent(id) };
  }

  public IReadOnlyList<ItemRef> FilesToWrite { get; } = Array.Empty<ItemRef>();
  public IReadOnlyList<ItemRef> FilesToDelete { get; }
  public void ApplyTo(SoftwareSystem system) => system.RemoveComponent(id);
}
```

When the files depend on the system's state, work them out in `ApplyTo`, as
`EditSystemDetailsChange` does (a new system ID rewrites every component file, since each records
its owner's ID). `RemoveComponentChange` adds its build units' files to `FilesToDelete`, and
`EditComponentChange` with a new ID rewrites its build units' files under the new ID and deletes the
old ones, since their file names carry the component's ID. `OpenSystem.Save` merges every change's
lists, drops writes for items that no longer exist, and turns them into deletes. To add a new kind
of edit, add a class in `Editing/Changes/`; don't add a write path that skips `Apply`.

The one exception is this machine's own code location (`OpenSystem.SetMachineCodeLocation` and
`PickCodeLocationSource`): it's written to the settings file right away and isn't unsaved work
([decision D4](../../../specs/001-initialize-system-components/architecture/decisions/code-location-storage/question.md)).
For a system never saved, it's held and written at the first save.

## Write methods return nothing; screens reload on `Changed`

Following [Code Style](../../conventions/code-style.md), every method that changes state returns
`void` or `Task`: `OpenSystem.Apply`, `Save`, `SetMachineCodeLocation`, `SetSharedCodeLocation`,
`PickCodeLocationSource`, the `SoftwareSystem` edit methods, and the `Set…` methods on
`ICodeLocationSettings`. `OpenSystem` raises `Changed` after any of them so screens re-read what
they show. Only reads (`Load`, `Get`, `CheckFolder`, `CodePathFor`) and the factories that make an
`OpenSystem` (`SystemSessions.CreateNew`, `Open`) return values.

`Changed` is an `EventHandler<SystemChangedEventArgs>`. `Change` is the change `Apply` just
applied, or null after `Save` and the code location methods. Screens still re-read everything;
they read `Change` only to keep screen state a plain reload would lose (for example, the map
keeping a box's spot when its ID changes). Change classes expose what a screen needs for that,
such as `EditComponentChange`'s `CurrentId` and `Id`.

## Domain rules live in `Systems/` and throw `DomainRuleException`

Every rule about a system and its components is checked in `SoftwareSystem`, `ItemId` or
`ItemName`, and a broken rule throws `DomainRuleException` with a message written for the user
(the app shows it in the dialog). Rules are checked before anything changes, so a change that
breaks a rule leaves the system as it was, and `OpenSystem.Apply` doesn't add it to the pending
list.

```csharp
public void EditComponent(ItemId currentId, ItemId id, string name, string? description)
{
  int index = IndexOfComponent(currentId);
  RequireComponentIsUnique(currentId, id, name);

  components[index] = new Component(id, name, description, Id);
}
```

Rules in the code today:

- An ID uses only `a-z`, `0-9` and `-` and starts with a letter (`ItemId.Parse`), because item
  files are named after it.
- A name can't be blank (`ItemName.RequireValid`).
- Component IDs and names are unique within a system, and names are compared ignoring capital
  letters (`ItemName.IsSame`).
- A component holds its build units (`Component.BuildUnits`). Build unit IDs use the same format;
  IDs and names are unique within their component, names ignoring capital letters. Removing a
  component removes its build units; a component ID change keeps them.
- A code path (`CodePath`) is relative, uses `/`, and never leaves the code location.
  `OpenSystem.CodePathFor` turns a typed or picked path into one against the code location in use,
  and refuses it when there's no code location or the path is outside it. It doesn't check that the
  path exists.

A saved system is rebuilt with `SoftwareSystem.Restore`, which goes through the same rules as
making one, so a folder edited by hand can't load a system that breaks them.

## Ports with one JSON implementation each, wired by hand

Anything that touches disk sits behind an interface in this module: `ISystemFolderStore`
(`Storage/`) and `ICodeLocationSettings` (`Settings/`). `Editing/` depends only on the interfaces.
There's no dependency injection container: the app builds the real ones with `new` in
`src/Apps/VizArchitect.App.Desktop/App.axaml.cs`, and unit tests pass fakes.

```csharp
JsonSystemFolderStore store = new JsonSystemFolderStore();
JsonCodeLocationSettings codeLocationSettings = new JsonCodeLocationSettings(CodeLocationSettingsPath());
SystemSessions sessions = new SystemSessions(store, codeLocationSettings);
```

`JsonCodeLocationSettings` takes its file path in the constructor; the app passes
`<app-data>/VizArchitect/code-locations.json`.

## The system folder: one JSON file per item, with its own file shapes

A system folder holds `system.json` at the root, one `components/<component-id>.json` per
component, recording its owner's ID, and one `build-units/<component-id>.<build-unit-id>.json` per
build unit, recording its owner component's ID
([decision D2](../../../specs/001-initialize-system-components/architecture/decisions/system-folder-format/question.md)).
A build unit's file name carries its component's ID as an exception to "named after the item",
since build unit IDs are unique only within their component
([decision D4](../../../specs/003-component-build-units/architecture/decisions/build-unit-files/question.md)).
`JsonSystemFolderStore` keeps the file names in constants (`SystemFileName`,
`ComponentsFolderName`, `BuildUnitsFolderName`, `ItemFileExtension`).

- What a file holds is a separate record in `Storage/` (`SystemFileDocument`,
  `ComponentFileDocument`, `BuildUnitFileDocument`), with IDs as plain strings. Domain types are
  never serialized directly; the store maps between the two.
- Both JSON classes use `JsonSerializerDefaults.Web` (camelCase names) with `WriteIndented = true`
  and `IndentSize = 2`.
- `system.json` carries `FormatVersion` (`JsonSystemFolderStore.FormatVersion`, now `2`; version 1
  folders, which have no build units, still open). `Load` refuses a folder written with a newer
  version, with a `SystemFolderException` asking the user to update the app.
- An unreadable `code-locations.json` becomes an `IOException` naming the file, which the app shows
  as an error like any other disk problem.

## Every file write goes through `SafeFileWriter`

Both `JsonSystemFolderStore` and `JsonCodeLocationSettings` write through
`SafeFileWriter.Write` (`Storage/SafeFileWriter.cs`), which writes to `<file>.saving` and then
moves it over the real file. A failure part-way never leaves a half-written file. Don't call
`File.WriteAllText` directly for a file the module owns.

## Bad files become `SystemFolderException` with a message that names the file

When a system folder can't be read, `JsonSystemFolderStore.Load` throws `SystemFolderException`
with a user-facing message naming the file at fault, and keeps the original as the inner
exception. It wraps each kind of problem the same way: a missing `system.json`, JSON that can't be
parsed (`ReadDocument`), a bad ID (`ParseId`), a component file owned by another system, a build
unit file whose name doesn't match its data or whose component isn't in the system, a bad code
path, and a domain rule the saved system breaks (around `SoftwareSystem.Restore`).

```csharp
catch (DomainRuleException exception)
{
  throw new SystemFolderException($"{Path.GetFileName(filePath)} has a bad ID: {exception.Message}", exception);
}
```

A component file owned by another system is an error, not skipped.

## Value types are built through named factories

Types with rules for how they're made hide their constructor and expose named static factories:
`ItemId.Parse`, `ItemRef.TheSystem` / `ItemRef.ForComponent`, `FolderCheck.Usable` /
`FolderCheck.NotUsable`, and `SoftwareSystem.Restore`. Small value types are immutable, with
get-only properties set in the constructor (`Component`, `MachineCodeLocation`, `FolderCheck`) or
are records (`ItemId`, `ItemRef`, the file documents). Classes are `sealed` (the two exception
classes are the exception).

## Domain names, and `SoftwareSystem`

Types use the domain's words (system, component, code location, pending changes). The domain's
"System" is `SoftwareSystem` in code, because `System` is .NET's root namespace (see the comment
on `Systems/SoftwareSystem.cs`). The XML doc comments and user-facing messages are plain English
("There's no component with the ID …").

## Testing

- Unit tests are in `tests/Core/VizArchitect.Core.Tests`, mirroring the source folders:
  `Systems/SoftwareSystemTests.cs`, `Editing/OpenSystemTests.cs`,
  `Editing/Changes/ComponentChangeTests.cs`, and so on. See [Unit Tests](../test-suites/unit-tests/README.md).
- Use the hand-written fakes in `tests/Core/VizArchitect.Core.Tests/Fakes/` instead of a mocking
  library: `FakeSystemFolderStore` records each save and can be told to fail a load or save, or
  answer a folder check; `FakeCodeLocationSettings` keeps settings in memory.
  `VizArchitect.App.Desktop.Tests` references this project to reuse them.
- `JsonSystemFolderStore` and `JsonCodeLocationSettings` are tested against real files in
  `tests/Core/VizArchitect.Core.IntegrationTests` (`Storage/`, `Settings/`), each test in its own
  `TempFolder`. See [Integration Tests](../test-suites/integration-tests/README.md).
- Test names are `Method_WhatHappens` (for example
  `Save_WhenTheFolderCannotBeWritten_ThrowsAndLeavesExistingFilesWhole`), and each test is split
  with `// Given`, `// When`, `// Then` comments.
