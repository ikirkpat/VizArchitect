## Decision (2026-12-01)

**On every box** ([on-every-box.md](on-every-box.md)). Asked after clarifying that "building the
map" means Core working out a level (open, expand, any change, another app's save), not Generate
Code and not repainting the canvas. Design note: `CodeMapBuilder` itself stays disk-free;
`OpenSystemApi.CodeMapFor` fills each box's spot right after it, through `CodeSpotFinder` and a
disk-check port, so the builder's unit tests don't change.

# D2: How does an app ask Core where a box's code is written?

**What this decision is solving**

Both apps need, for a box: the full path of its file on this machine and its line; or why that
can't be given ("No code location set", "Code not found", "Refresh needed"); or that the box has
nothing to open (namespace, folder, package, component, a build unit whose code path is a folder).
Working that out touches the disk (does the file exist? is the code path a folder?).

| Today | Where |
|---|---|
| A code map is one read, worked out with no disk access | `src/Core/VizArchitect.Core.Api/CodeBoxDto.cs:22`, `src/Core/VizArchitect.Core/ApiAdapters/OpenSystemApi.cs:64` |
| The desktop builds a box's menu when the box is selected | `src/Apps/VizArchitect.App.Desktop/ViewModels/CodeLevelViewModel.cs:80`, `ComponentLevelViewModel.cs:62` |
| The command-line `map show` maps every box of a code map | `src/Apps/VizArchitect.App.Cli/Output/OutputMapper.cs:176` |

**Fixed either way:** Core stores each type's and member's place (a path inside the code location
and a line); a code file's path is worked out from its folders; Core does every disk check; the
answer is `CodeSpotDto(string? FilePath, CodePath? Path, int? Line, string? Problem)`.

**The question**

> "Should Core answer 'where is this box's code' on demand for one box, or put the answer on every box of every code map?"

**Why it matters**

Core.Api has one method per user action and reads return values (Core.Api module doc); both
options follow that. The difference is cost and coupling: the map is rebuilt after every change
and is a pure, disk-free read today (Core module doc, `CodeMaps/`: "Read only; it changes nothing").

**Options**

| Option | File | Summary |
|---|---|---|
| On-demand read | [on-demand-read.md](on-demand-read.md) | New read `IOpenSystem.CodeSpotFor(CodeBoxRef)`, called when a box's menu is built, on Ctrl+G, and per box by `map show`. |
| On every box | [on-every-box.md](on-every-box.md) | `CodeBoxDto` gains `CodeSpotDto? Spot`, filled while the map is built. |

**Recommendation**

On-demand read. The map stays free of disk checks, the desktop asks only about the one box the
architect right-clicked, and both apps share one method. Put it on every box only if the map
itself should show something per box (for example a "code not found" badge on each type).
