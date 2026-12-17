# VizArchitect — Design Notes

Early design decisions, recorded before any code exists. Each note describes **intent**, not built
code. Once a note's code exists, it gets a proper architecture doc under `docs/architecture/`
(for example, through `/mich-docs-init-module-architecture` for a module), and the note points to
that doc instead.

Product decisions these notes rely on live in [discovery/general.md](discovery/general.md).

_Started 2026-11-24._

## Source layout

Projects are grouped by kind (answers D1.1, D2.4, D3.4, D4.2):

```
src/
  Core/
    VizArchitect.Core/              (D4)
    VizArchitect.CodePort/          (D1)
  Adapters/
    VizArchitect.CodePort.Net/      (D2)
  Apps/
    VizArchitect.App.Desktop/       (D3)
tests/
  (mirrors src/)
```

How the tests are named and organized inside `tests/` is still open.

## D1. VizArchitect.CodePort module

**Status:** Planned. No code yet.

### What we decided

- **There will be a module named `VizArchitect.CodePort`.** (Every project name starts with
  `VizArchitect.`)
- **It holds the ports for generating and specifying code visualizations and changes to the
  code.**
- **It holds only abstractions, not implementations.**

### What follows from this (our reading, not confirmed)

- "Ports" suggests the **ports and adapters** pattern: the core of VizArchitect depends only on
  these abstractions, and **language adapters** implement them. That matches the product's
  language adapters (Q8, Q9), which other people can write.
- "**Generating** code visualizations" would cover what an adapter does when it reads code into
  the map:
  - reading a build unit's code into the levels below it (U2),
  - asking for what it needs to find that code (U3),
  - following an entry point to its tree of build units (U7, Q46),
  - finding dependencies between build units, including across languages (U4, Q42),
  - providing the two groupings, folder and logical (Q6).
- "**Specifying** changes to the code" would cover planning:
  - the kinds of plan change: add, change, remove, rename, and move (Q41, G6),
  - planned item details, where only a name is required (G5),
  - language-specific planning help from the adapter (Q9),
  - the build spec export (Q2, Q39).
- Because it's abstractions only, VizArchitect.CodePort is the **public contract** that outside adapter
  authors build against (Q8). Changes to it are expensive once adapters exist, which is the same
  risk as **Hard adapter contract** in discovery.
- It fits this repo's definition of a module (`docs/architecture/modules/README.md`): it's shared
  by the core and every adapter, and isn't specific to one service.

### Open questions

| # | Question | Why it matters |
|---|---|---|
| D1.1 | ~~Where will VizArchitect.CodePort's source live (e.g. `src/VizArchitect.CodePort`)?~~ | **Answered:** src/Core/VizArchitect.CodePort (see Source layout). |
| D1.2 | ~~Is VizArchitect.CodePort one module for both generating and specifying, or will those split later?~~ | **Answered:** One module for both generating and specifying. Split later only if it becomes a problem. |
| D1.3 | ~~Is the adapter contract versioned, so older adapters keep working when VizArchitect.CodePort changes?~~ | **Answered:** Not until outside adapters are possible. In v1 the only adapter ships with the app (D3.2), so the contract can change freely. |

### Next step

When VizArchitect.CodePort has code, run:

```text
/mich-docs-init-module-architecture Name: VizArchitect.CodePort, Source: src/Core/VizArchitect.CodePort
```

## D2. VizArchitect.CodePort.Net adapter

**Status:** Planned. No code yet.

### What we decided

- **There will be an adapter for .NET code named `VizArchitect.CodePort.Net`.**

### What follows from this (our reading, not confirmed)

- VizArchitect.CodePort.Net **implements the abstractions in VizArchitect.CodePort** (D1). It's the first language adapter,
  and the one v1 ships with (Q8, Q40).
- The name suggests a pattern for future adapters, **`VizArchitect.CodePort.<Language>`** (for example,
  `VizArchitect.CodePort.TypeScript`). See D2.1.
- Based on the product decisions, VizArchitect.CodePort.Net would need to:
  - ask for a `.csproj` file as a build unit's entry point (U3),
  - follow project references from an entry point to its tree of build units (U7, Q46),
  - read each build unit's code into Folder / Group, Type, and Member (U2, Q10), with both
    groupings: file folders and namespaces (Q6),
  - find the four kinds of dependency (calls, inheritance or implements, held references, use in
    signatures) within and between build units (Q42, U4),
  - leave NuGet packages it can't read for other adapters to try, and otherwise for external
    boxes (Q47),
  - give .NET-specific planning help, such as which kinds of things can be planned in .NET and
    the .NET terms used in the build spec (Q9).
- Like every adapter, it must fill every level it's responsible for (Q11).

### Open questions

| # | Question | Why it matters |
|---|---|---|
| D2.1 | ~~Is `VizArchitect.CodePort.<Language>` the naming rule for all adapters, including ones other people write?~~ | **Answered:** Ours only. Adapters we build follow VizArchitect.CodePort.<Language>. Outside authors name theirs however they like, without the VizArchitect prefix. |
| D2.2 | ~~Which .NET languages does it cover: C# only, or also F# and VB?~~ | **Answered:** C# only for now. F# and VB may come later, in this adapter or as separate ones. |
| D2.3 | ~~Can a solution file (`.sln`) be an entry point, or only project files (`.csproj`)?~~ | **Answered:** A component's entry point is a .csproj only. A .sln could later power a separate system-level helper that sets up the whole system at once (not in v1). |
| D2.4 | ~~Where will its source live (e.g. `src/VizArchitect.CodePort.Net`)?~~ | **Answered:** src/Adapters/VizArchitect.CodePort.Net (see Source layout). |

### Next step

When VizArchitect.CodePort.Net has code, document it with `/mich-docs-init-module-architecture` (if it's
treated as a module), the same way as VizArchitect.CodePort (D1).

## D3. VizArchitect.App.Desktop component

**Status:** Built (spec 001). Its architecture doc is
[docs/architecture/components/vizarchitect-app-desktop/](../architecture/components/vizarchitect-app-desktop/README.md);
the notes below are the original intent.

### What we decided

- **There will be a component named `VizArchitect.App.Desktop`.**
- **It's the desktop application**: the v1 front end (Q44).
- **It's what the user interacts with, and it talks to the VizArchitect.CodePort adapters**
  (D1, D2).
- **It's built with Avalonia** (D5).

### What follows from this (our reading, not confirmed)

- It's a **component** in this repo's sense: a deployable application. Once it has code, it gets a
  row in `docs/architecture/services.md` and its own folder under `docs/architecture/components/`,
  through `/mich-docs-init-component-architecture`.
- It would handle the user-facing parts of the product decisions (the logic behind them lives in
  `VizArchitect.Core`, D4): opening and creating system
  folders (Q13, G1), the canvas with drill-down, zoom, pan, breadcrumbs, and search (G3), creating
  systems, components, and build units (U1, U2), the "add from entry point" and "hide external
  boxes" buttons (U7), planning (Q41), the plan change list (G7), the last refresh time (G8), and
  build spec export (Q2, Q39).
- It uses `VizArchitect.Core` for the product logic (D4), and reaches adapters such as
  `VizArchitect.CodePort.Net` only through the `VizArchitect.CodePort` abstractions, never by
  depending on one adapter directly (see D4.1).
- The name suggests a pattern for future front ends, **`VizArchitect.App.<Kind>`** (for example,
  an IDE extension), which fits "several front ends sharing one core" (Q44). See D3.1.

### Open questions

| # | Question | Why it matters |
|---|---|---|
| D3.1 | ~~Does the shared core live in its own module, or inside the desktop app?~~ | **Answered by D4:** its own module, `VizArchitect.Core` |
| D3.2 | ~~How does the desktop app find and load adapters ("installed adapters", Q47)? Are they shipped with the app, installed separately as plug-ins, or both?~~ | **Answered:** Bundled only in v1. The app ships with the .NET adapter built in. Loading outside adapters comes later. |
| D3.3 | ~~Which operating systems does the desktop app run on: Windows only, or also macOS and Linux?~~ | **Answered:** Windows, macOS, and Linux, from the start. |
| D3.4 | ~~Where will its source live (e.g. `src/VizArchitect.App.Desktop`)?~~ | **Answered:** src/Apps/VizArchitect.App.Desktop (see Source layout). |

### Next step

Done: documented in
[docs/architecture/components/vizarchitect-app-desktop/](../architecture/components/vizarchitect-app-desktop/README.md).

## D4. VizArchitect.Core module

**Status:** Built (spec 001). Answers D3.1. Its architecture doc is
[docs/architecture/modules/VizArchitect.Core.md](../architecture/modules/VizArchitect.Core.md); the
notes below are the original intent.

### What we decided

- **There will be a module named `VizArchitect.Core`.**
- **It holds the core shared by every front end** (Q44), so it isn't built inside
  `VizArchitect.App.Desktop` (D3).

### What follows from this (our reading, not confirmed)

- It would hold the product logic that doesn't depend on a screen:
  - system folders: creating, opening, and saving them, including the root index file (Q13, Q18,
    Q20, G1),
  - systems, components, build units, and modules (U1, U2, U5),
  - the actual state and refreshing it, including entry point sync (Q21, Q46), "code not found"
    flags (U6), and the last refresh time (G8),
  - plans as diffs: the kinds of change, mismatch flags, and marking changes "built" (Q18, Q23,
    Q41, G6, Contradiction B),
  - integration patterns, integration points, and abstract systems (Q27 to Q34, Q45),
  - dependency roll-up between levels (Q42),
  - build spec export (Q2, Q39).
- The likely dependencies between the four pieces:

  ```
  VizArchitect.App.Desktop    (component: screens and user input)
          │ uses
  VizArchitect.Core           (module: product logic)
          │ uses
  VizArchitect.CodePort       (module: abstractions only)
          ▲ implements
  VizArchitect.CodePort.Net   (adapter: .NET)
  ```

  Core works with adapters only through VizArchitect.CodePort, so it never depends on a specific
  adapter. D3 says the desktop app "interfaces with the CodePort adapters"; in this picture, it
  does so through Core. See D4.1.
- Being a module, it gets a doc through `/mich-docs-init-module-architecture` once it has code.

### Open questions

| # | Question | Why it matters |
|---|---|---|
| D4.1 | ~~Does the desktop app talk to adapters only through Core, or also directly through VizArchitect.CodePort (for example, to load them, D3.2)?~~ | **Answered:** The desktop app finds and loads adapter plug-ins and hands them to Core. All actual work with adapters (reading code, planning help) goes through Core. |
| D4.2 | ~~Where will its source live (e.g. `src/VizArchitect.Core`)?~~ | **Answered:** src/Core/VizArchitect.Core (see Source layout). |

### Next step

Done: documented in [docs/architecture/modules/VizArchitect.Core.md](../architecture/modules/VizArchitect.Core.md).

## D5. UI framework for VizArchitect.App.Desktop

**Status:** Decided 2026-11-24: **Avalonia**. Answers D3's choice of UI framework.

### What we decided

- **VizArchitect.App.Desktop is built with Avalonia.**
- **The map canvas is our own Avalonia control that draws with Skia**, as in the spike, not a
  graph library (D5.4).
- **Boxes are placed and lines routed by MSAGL**, Microsoft's .NET layout library, using the
  `Msagl` NuGet package (D5.5).
- **Users can drag boxes to rearrange the map, but their positions aren't saved** for now
  (D5.8).
- The choice came from a throwaway spike: the same small map canvas, built twice.
  1. **Avalonia**: all-.NET, runs on Windows, macOS, and Linux (D3.3).
  2. **One web option**: React Flow with ELK.js for layout, in an Electron shell.
- The spike is thrown away. Its results are kept below.

### Why Avalonia

- **Both options were smooth on the views the product actually shows.** Drilled-in views of a
  few dozen boxes ran at 60 frames per second, the display's limit, in both.
- **Avalonia stayed smooth at scale; the web option didn't.** With all 2,000 boxes and 5,000
  lines on screen, Avalonia zoomed at 49 frames per second and React Flow at 2.8.
- **Core and the C# adapter run in the same process.** The web option needs a separate .NET
  process and a bridge to talk to it, which the spike didn't even build.
- **The web option's main advantage didn't show up.** Its graph libraries are more mature, but
  ELK.js was slower than MSAGL (the .NET layout library) on the large graph.
- **The web option had extra Linux packaging trouble.** Electron wouldn't start without turning
  off Chromium's sandbox.

### Spike results (2026-11-24)

Run on Linux (Wayland, RTX 5060 Ti). Both versions used exactly the same made-up graph: 2,137
boxes (1,950 types) and 5,000 lines, with some planned items.

| | Avalonia + MSAGL | React Flow + ELK.js (Electron) |
|---|---|---|
| Zooming, normal views | 60 fps | 60 fps |
| Zooming, all 2,000 boxes on screen | 49 fps | 2.8 fps |
| Layout, normal views | 1–99 ms | 8–146 ms |
| Layout, 2,000 boxes with no grouping | 4.3–4.9 s | 7.5–10.4 s |
| Drill-down, breadcrumbs, rolled-up lines, planned styling | All worked | All worked |
| Code size | About 1,700 lines of C# | About 1,150 lines of TypeScript, CSS, and JS |
| Talks to `VizArchitect.Core` | Same process | Needs a .NET side process and a bridge (not built) |

Other findings:

- **A view of 2,000 boxes with no grouping is unreadable in any framework or layout.** Drill-down
  and rolled-up lines are what make large systems readable.
- **The Avalonia canvas was a custom control that draws with Skia**, not one of the Avalonia
  graph libraries. Its speed came from drawing only what's on screen, skipping text too small to
  read, and merging lines into a few shapes.
- **MSAGL's force-directed layout failed on the large graph**: all boxes in one column, 8.2 s.
  Its MDS layout worked. MSAGL's options are poorly documented.
- **Avalonia 12 has small API changes from 11**, and most online examples are for 11.

The spike's code lived in `spikes/` on its own branch, which was deleted once D5 was decided
(D5.3). The results above are what's kept.

### Options considered (2026-11-24)

| Option | For | Against |
|---|---|---|
| **Avalonia** | All-.NET, so Core and the C# adapter run in the same process. MIT license. Runs on all three OSes. Draws with Skia, which suits a custom canvas. | The Avalonia graph libraries we found are young (mostly 0.x versions). We'd likely build our own canvas control. |
| **Uno Platform** | All-.NET, runs on all three OSes | Fewer graph and diagram libraries; not in the spike |
| **Web UI + .NET backend** (Electron or Tauri shell) | The most mature graph libraries (React Flow, Cytoscape.js, ELK.js) | Two languages, plus a bridge between the UI and a separate .NET process for Core |
| **.NET MAUI** | All-.NET | No official Linux desktop support, so it fails D3.3. Ruled out. |

Avalonia graph libraries found: Nodely, FlowGraph, NodeEditor (wieslawsoltes), Plexus, and
AvaloniaGraphControl. Their performance claims come from the authors, not independent tests.

### What the spike was judged on

Both versions used the **same made-up graph**, about 2,000 boxes and 5,000 lines (D5.1), and were
judged on:

- smooth scroll-to-zoom and drag-to-pan (G3),
- double-click to drill down, and breadcrumbs back up (G3),
- automatic layout of boxes and lines that's readable without hand-arranging,
- rolled-up lines between boxes (Q42),
- planned items looking clearly different from existing ones,
- how hard each was to build, and how it would connect to `VizArchitect.Core` (D4).

### Open questions

| # | Question | Why it matters |
|---|---|---|
| D5.1 | ~~How big should the spike's test graph be?~~ | **Answered:** About 2,000 boxes and 5,000 lines. |
| D5.2 | ~~How much time does the spike get?~~ | **Answered:** No time limit is enforced. |
| D5.3 | ~~Where does the spike's code live: a branch, or a separate `spikes/` folder that's deleted afterward?~~ | **Answered:** A `spikes/` folder on its own branch, deleted once D5 is decided. |
| D5.4 | ~~Do we build our own canvas control, as the spike did, or try one of the Avalonia graph libraries?~~ | **Answered (2026-11-24):** Our own canvas control. It was proven at 49 fps with 2,000 boxes, and it's shaped to our map. The libraries checked were NodeEditorAvalonia, Nodely, Plexus, FlowGraph, AvaloniaGraphControl, and GoDiagram. The free ones either draw one control per box (the approach that slowed React Flow down), are node editors for visual programming, or are very young. GoDiagram is mature but paid per developer. The cost: selection, search highlighting, and editing are built by hand. |
| D5.5 | ~~Is MSAGL the layout library for the real app?~~ | **Answered (2026-11-24):** Yes, MSAGL. It's proven in the spike (drilled-in views in 1–99 ms), pure .NET, MIT, and runs on all three OSes. It also has what dragging boxes needs: line routers that don't move boxes (`SplineRouter`, `RectilinearEdgeRouter`, `StraightLineEdges`), a drag helper (`IncrementalDragger`), and position locks for re-layout (`CreateLock`). Use the `Msagl` package (1.2.1 at the time), published from Microsoft's repo by MSAGL's original author. The spike used the older `Microsoft.Msagl` 1.1.6, and `AutomaticGraphLayout` stopped at 1.1.12 in 2021. The force-directed layout's failure in the spike was most likely our setup: it refines existing positions (its docs suggest running MDS first), and the spike started every box at the same point. Other options checked: ELK run in .NET through ClearScript (the fallback if MSAGL falls short), Graphviz through `Rubjerg.Graphviz`, `Nodely.Algorithms`, GraphShape, and writing our own. The risk: MSAGL is kept up by about one person, with a release every year or two. It's MIT and pure .NET, so we could keep our own copy if needed. **Superseded (2026-11-30):** the automatic layout now groups boxes by how far they are from the scope (scope first, then one group per build unit or package), in columns or rows, with no dependency layering; MSAGL was removed. |
| D5.6 | When do we check Avalonia on Windows and macOS? | The spike only ran on Linux, and D3.3 requires all three. |
| D5.7 | How does the canvas show lines to boxes outside the current view? | Inside a folder, most lines lead elsewhere, so the spike's folder views looked nearly empty. Neither spike solved this. |
| D5.8 | ~~Can users drag boxes to rearrange the map, and if so, are their positions saved?~~ | **Answered (2026-11-24):** Users can rearrange boxes. Saving their positions is left for later, so Core doesn't store box positions for now. Dragging itself is easy (our canvas plus MSAGL). Saving positions later means storing them in the system folder (Core, D4), keeping them through refreshes, handling boxes that appear or disappear, and a rule for whether hand-placed or automatic positions win. |

### What follows from this (our reading, not confirmed)

- `VizArchitect.App.Desktop` is a .NET project that references `VizArchitect.Core` directly, in
  the same process, as D4 pictures it.
- The Avalonia version in use when the spike ran was 12.1.6.
- Because positions aren't saved (D5.8), a rearranged view goes back to MSAGL's automatic layout
  whenever it's laid out again: when the user leaves the view and comes back, on refresh, or when
  the app restarts. Whether a rearrangement should last while the app stays open is a later
  choice.
- Dragging a box only re-routes the lines (MSAGL's routers, which don't move other boxes). It
  doesn't re-run the layout.

### Next step

The canvas in `VizArchitect.App.Desktop` can be built. D5.6 and D5.7 can be answered while it's
built.

## D6. Editing class and file nodes with a code-style editor

**Status:** Future product idea. Not decided.

### Idea

- Users could create or edit class-level and file-level nodes in a code-editor-style interface.
- The editor might accept pseudocode rather than requiring valid, compilable source code.
- This could give users another way to shape planned architecture alongside the visual editing
  workflow.

### Open questions

| # | Question | Why it matters |
|---|---|---|
| D6.1 | Which class and file details should users be able to create or edit? | Sets the first version's scope. |
| D6.2 | Should the editor use pseudocode or language-aware syntax? | Affects how approachable and precise editing is. |
| D6.3 | How should editor changes update the architecture graph? | Keeps written edits and the visual plan in sync. |
