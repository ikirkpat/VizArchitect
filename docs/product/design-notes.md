# VizArchitect — Design Notes

Early design decisions, recorded before any code exists. Each note describes **intent**, not built
code. Once a note's code exists, it gets a proper architecture doc under `docs/architecture/`
(for example, through `/mich-docs-init-module-architecture` for a module), and the note points to
that doc instead.

Product decisions these notes rely on live in [discovery.md](discovery.md).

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

**Status:** Planned. No code yet.

### What we decided

- **There will be a component named `VizArchitect.App.Desktop`.**
- **It's the desktop application**: the v1 front end (Q44).
- **It's what the user interacts with, and it talks to the VizArchitect.CodePort adapters**
  (D1, D2).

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

When VizArchitect.App.Desktop has code, document it with `/mich-docs-init-component-architecture`.

## D4. VizArchitect.Core module

**Status:** Planned. No code yet. Answers D3.1.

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

When VizArchitect.Core has code, run:

```text
/mich-docs-init-module-architecture Name: VizArchitect.Core, Source: src/Core/VizArchitect.Core
```

## D5. UI framework for VizArchitect.App.Desktop

**Status:** Not decided. A spike comes first.

### What we decided

- **Before choosing, we build a throwaway spike**: the same small map canvas, built twice.
  1. **Avalonia**: all-.NET, runs on Windows, macOS, and Linux (D3.3).
  2. **One web option**: for example, React Flow with ELK.js for layout, in a desktop shell.
- The spike is thrown away. It exists only to inform D5.

### Options considered (2026-11-24)

| Option | For | Against |
|---|---|---|
| **Avalonia** | All-.NET, so Core and the C# adapter run in the same process. MIT license. Runs on all three OSes. Draws with Skia, which suits a custom canvas. | The Avalonia graph libraries we found are young (mostly 0.x versions). We'd likely build our own canvas control. |
| **Uno Platform** | All-.NET, runs on all three OSes | Fewer graph and diagram libraries; not in the spike |
| **Web UI + .NET backend** (Electron or Tauri shell) | The most mature graph libraries (React Flow, Cytoscape.js, ELK.js) | Two languages, plus a bridge between the UI and a separate .NET process for Core |
| **.NET MAUI** | All-.NET | No official Linux desktop support, so it fails D3.3. Ruled out. |

Avalonia graph libraries found: Nodely, FlowGraph, NodeEditor (wieslawsoltes), Plexus, and
AvaloniaGraphControl. Their performance claims come from the authors, not independent tests.

### What the spike should show (our proposal, not confirmed)

Both versions use the **same made-up graph**, about 2,000 boxes and 5,000 lines (D5.1), and are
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
