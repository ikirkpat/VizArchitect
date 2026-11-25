# D4: How are build units laid out in the system folder?

## Decision (2026-11-25)

**Component ID in the file name.** `build-units/<component-id>.<build-unit-id>.json`, with ownership still read from the file's data. This is an exception to request 001 D2's "file named after the item" rule; `FormatVersion` goes to 2.

## What this decision is solving

Build units are saved in the system folder at File → Save and loaded when it's opened (request 6).
The folder format (request 001, D2) says: a folder per level, side by side; one JSON file per item,
**named after the item**; ownership tracked **by data in the file, not by folders**. But a build
unit's ID is unique only within its component (OQ2), so two build units in different components
can share an ID, and `build-units/<id>.json` would clash.

| Current state | Where |
|---|---|
| Folder format decision: folder per level, file named after the item, ownership in data | `specs/001-initialize-system-components/architecture/decisions/system-folder-format/question.md:5` |
| `components/<id>.json`, recording the owner system's ID | `src/Core/VizArchitect.Core/Storage/JsonSystemFolderStore.cs:15`, `:125` |
| `ItemRef` points at the system or one component | `src/Core/VizArchitect.Core/Storage/ItemRef.cs:9` |
| `FormatVersion` is 1; a newer version is refused | `src/Core/VizArchitect.Core/Storage/JsonSystemFolderStore.cs:13`, `:57` |

## What's fixed

- One JSON file per build unit, in a `build-units/` folder next to `components/`, holding its ID,
  name, description, code path and owner component ID.
- `ItemRef.ForBuildUnit(componentId, buildUnitId)`; change classes name the files they touch.
- A component ID change rewrites its build units' files and deletes the old ones; removing a
  component deletes them. A system ID change doesn't touch them (they record their component, not
  the system).
- `FormatVersion` goes to 2. A version 1 folder still opens (it just has no build units). An older
  app refuses a version 2 folder, so it can't leave build unit files behind when it removes a
  component.
- Request breakdown 3.2 (IDs unique only within a component) is a product answer and isn't
  reopened here.

## The question

> "How is a build unit's file named so two build units with the same ID in different components
> don't clash?"

## Why it matters

No option follows the folder format exactly: unique file names need the component's ID somewhere
in the path, and the format says the file is named after the item and ownership isn't in the
folder structure. The pick decides which of those two rules gets an exception, and how a
hand-edited or merged folder is read.

## Options

| Option | File | Summary | Breaks |
|---|---|---|---|
| Component ID in the file name | [component-id-in-file-name.md](component-id-in-file-name.md) | `build-units/<component-id>.<build-unit-id>.json`. IDs can't hold a `.`, so the name splits cleanly. Ownership is still read from the file's data; the loader refuses a file whose name and data disagree. | "File named after the item": the name also carries the owner. |
| Folder per component | [folder-per-component.md](folder-per-component.md) | `build-units/<component-id>/<build-unit-id>.json`. The file is named after the item; the folder groups them by component. | "Ownership isn't in the folder structure." |

## Recommendation

**Component ID in the file name.** It keeps one flat folder per level and still reads ownership
from the data, so it bends the format the least. A component ID change is a set of file renames in
one folder. A folder per component would be the better choice if people often browse a system
folder by hand and want each component's build units grouped.
