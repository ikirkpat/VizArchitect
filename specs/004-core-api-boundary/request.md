# Request: Put an Api boundary between the desktop app and Core

**Source:** reported directly

> Establish a boundary between the App assembly and the Core assembly through a set of interfaces.
> These interfaces will live in a new assembly called VizArchitect.Core.Api. The App assembly will
> call it and the Core assembly will implement it. The App assembly will obviously have to be the
> one to trigger the dependency injection but the details of that dependency injection should live
> in the Core assembly. So the App assembly will simply call `services.AddVizArchitectCore(...)`.
> But everything else in the App assembly MUST go through the Api assembly. Domain types may not
> move into the Api assembly. Instead, use DTOs in the shape of structs or POCOs.

## Refactor goal

Today the desktop app (`VizArchitect.App.Desktop`) references `VizArchitect.Core` and uses its
types directly: the open-system and session classes, the domain entities (system, component, build
unit), the change classes it builds and applies, the domain value types (item ID, code path), the
error types it catches, and the JSON store and settings classes it creates at startup.

The refactor puts a boundary between them:

- **`VizArchitect.Core.Api`** (new assembly): a set of interfaces the app calls, plus DTOs (structs
  or POCOs) for what crosses the boundary. Core implements the interfaces. No domain entity moves
  into it.
- **`VizArchitect.Domain.Common`** (new assembly): the item ID, the code path, the choice of which
  code location is used (this machine's or the shared one), and both error types (a broken rule, an
  unreadable system folder) (OQ1, OQ7). Core, Core.Api and the app all reference it directly
  (OQ2). The name rules (not blank; same name ignoring capital letters) stay in Core.
- **Dependency injection**: the app triggers it by calling
  `services.AddVizArchitectCore(options => ...)`, passing an options object that holds, for
  example, where this machine's settings file lives (OQ4). How Core's pieces are registered lives in
  Core. Only Core goes in the container; the app asks it for the Core.Api services it needs and
  still builds its own window, view models and dialog service by hand (OQ3).
- **Everything else the app does with Core goes through Core.Api**, in the app's production code and
  in its tests (the "everything" answer). Core's types stay public; the rule is kept by convention
  and code review and written into the conventions docs (OQ5). The app's tests fake the Core.Api
  interfaces, with the fakes in the app's existing unit test project, which the headless UI tests
  already reuse (OQ6); they no longer use Core or Core's test fakes.

Why: so the app depends on a small, stable contract instead of Core's insides, and Core can change
behind it.

**Absolute terms:**

- "**everything** else in the App assembly MUST go through the Api assembly": means the app's
  production code and its test projects. The only direct use of Core is the one
  `AddVizArchitectCore(...)` call.
- "Domain types **may not** move into the Api assembly": no domain type is in Core.Api. Domain
  entities stay in Core. The small value types and the error types move to a new
  `VizArchitect.Domain.Common` assembly that Core, Core.Api and the app reference, so Api DTOs may
  carry them and the app may catch the errors.

## Behavior changes

None. The refactor changes how the app reaches Core, not what users see or can do. Every message
the user sees still comes from the same rules, worded the same way.

**Marks:** A = already in the product. B = in the product, needs to change. C = not in the product
yet. This is a refactor with no behavior changes, so every answer is A.

## Breakdown

The behavior to preserve: every action the desktop app carries out through Core today.

1. **How does the architect start a new system?**
   File → New system (or Ctrl/Cmd+N): after the unsaved-work question if needed, they enter an ID,
   a name and an optional description. A taken or badly formed ID, or a blank name, is refused with
   the reason shown in the dialog. The new system opens as unsaved work. — **A**

2. **How does the architect open a system?**
   File → Open system (or Ctrl/Cmd+O): after the unsaved-work question if needed, they pick a
   system folder. A folder that isn't a system folder, or can't be read, is refused with a message
   naming the problem; a folder saved by a newer version asks them to update the app. — **A**

3. **How does the architect save?**
   File → Save (or Ctrl/Cmd+S), enabled only with unsaved work. The first save asks where the
   folder goes and refuses a folder that isn't empty or new. A failed save keeps the unsaved work
   and shows what went wrong. — **A**
   1. **How does the architect see there's unsaved work?**
      The window title starts with `* ` until the next save. — **A**
   2. **What happens when they leave with unsaved work?**
      New system, Open system, Exit and closing the window ask Save / Discard / Cancel first.
      — **A**

4. **How does the architect change the system's details?**
   Edit system: ID, name and description, under the same rules as a new system. The breadcrumbs and
   title follow. — **A**

5. **How does the architect set where the code is?**
   Edit → Edit System Code Location (or Ctrl/Cmd+L): keep it on this machine only (remembered right
   away, never unsaved work) or share it with the system (unsaved work; only after the first save),
   and pick which one is used when there are both. The status bar shows the one in use. — **A**

6. **How does the architect see and change components?**
   As boxes on the System level. Add (from the empty-space menu, at the right-click spot), Edit,
   Rename and Remove (asks first; removes its build units too), under the ID and name rules. A
   component whose ID changes keeps its box's spot. — **A**

7. **How does the architect see and change build units?**
   By drilling into a component (double-click or Open), with breadcrumbs back. Add, Edit, Rename,
   Edit Code and Remove (asks first), under the ID and name rules within the component. A build unit
   whose ID changes keeps its box's spot. A component's level keeps its boxes' spots while the
   system is open, even after the component's ID changes. — **A**
   1. **How is a typed or picked code path turned into a build unit's code path?**
      It must be inside the code location in use and is kept relative to it; with no code location
      it's refused with the reason shown. Browse file… and Browse folder… start in the code
      location. — **A**

8. **How does the map keep up with changes?**
   Every change, save and code location change updates what's shown (boxes, breadcrumbs, title,
   status bar, empty hints) straight away. — **A**

9. **What does the status bar show?**
   When the code was last read ("Never refreshed" so far) and the code location in use. — **A**

10. **Where are systems and this machine's code locations kept?**
    In the system folder (written only at File → Save) and in this machine's settings file (written
    as soon as this machine's code location is set). The folder format doesn't change. — **A**

## Domain model

| Concept | Status | Meaning in this request |
|---|---|---|
| System | documented | Started, opened, edited and saved through the boundary. |
| Component | documented | Added, edited, renamed and removed through the boundary. |
| Build Unit | documented | Added, edited, renamed, re-pathed and removed through the boundary. |
| Code Location | documented | Set and picked through the boundary. |
| System Folder | documented | Opened and saved through the boundary. |
| Actual State | documented | Unchanged. |

### Behavior

The behavior of every concept stays as it is (see the breakdown). The refactor moves no rule,
policy or event.

## Domain changes

None. No behavior change was asked for or approved, so no concept is added, renamed, redefined or
retired.

## Non-functional requirements

None are stated. Implied by the request:

- **No visible change:** every action in the breakdown behaves, reads and fails exactly as it does
  today, on Windows, macOS and Linux.

## Open questions

- **OQ1** (Refactor goal, "may not"): Exactly which types move to `VizArchitect.Domain.Common`?
  The app uses today: the item ID, the code path, the broken-rule error, the unreadable-folder error,
  and the choice of which code location is used (this machine's or the shared one). Do all five
  move? Do the name rules (not blank; same name ignoring capital letters) move too, or stay in Core?
  **Answer:** The item ID, the code path, and the choice of which code location is used move to
  `VizArchitect.Domain.Common`. The name rules stay in Core. (The error types: see OQ7.)
- **OQ2** (Refactor goal, "everything"): May the app reference `VizArchitect.Domain.Common`
  directly, since the Api's DTOs carry its types, or only see it through Core.Api?
  **Answer:** Yes, the app references `VizArchitect.Domain.Common` directly.
- **OQ3** (Refactor goal, dependency injection): Is only Core registered in the container (through
  `AddVizArchitectCore`), with the app's own pieces (main window, view models, dialog service) still
  built by hand as today? Or does the app register its own pieces in the container too? The app's
  conventions say there's no container today.
  **Answer:** Only Core. `AddVizArchitectCore` registers Core; the app asks the container for the
  Core.Api services and builds its own window, view models and dialog service by hand as today.
- **OQ4** (Refactor goal, dependency injection): What does `AddVizArchitectCore(...)` take? For
  example, where this machine's settings file lives (today the app works that out from the user's
  app-data folder).
  **Answer:** An options object, e.g. `services.AddVizArchitectCore(options =>
  options.SettingsFilePath = ...)`, with room for more settings later.
- **OQ5** (Refactor goal, "everything"): How is "only through the Api" kept true? By Core's types
  being hidden from the app (so it can't compile against them), or by convention and review only?
  **Answer:** By convention and code review. Core's types stay public; the rule goes into the
  conventions docs.
- **OQ6** (Refactor goal, "everything" in tests): The app's tests use Core's in-memory fakes and
  build systems directly today. Going only through the Api means fakes of the Api's interfaces.
  Where do those live: in the existing app test projects, or a new shared test-support project
  (which would be another new project)?
  **Answer:** In the app's existing unit test project. The headless UI tests already reference it
  to reuse its fakes, so no new project.
- **OQ7** (OQ1, Refactor goal): The item ID and code path throw a broken-rule error when made from
  bad text. With the error types in Core.Api, which `VizArchitect.Domain.Common` can't reference,
  how should that work?
  **Answer:** Both error types (a broken rule, an unreadable system folder) live in
  `VizArchitect.Domain.Common`, next to the value types. This replaces the first OQ1 answer that put
  them in the Api.

## Completion checks

- [x] C1 every breakdown question has an answer, or an open question that asks for it.
- [x] C2 every domain concept in the breakdown is in the **Domain model**.
- [x] C3 every concept the request adds, renames, redefines or retires is in **Domain changes**,
  and nothing else is.
- [x] C4 every open question has an answer.
- [x] C5 nothing outside the **Refactor goal** cites or refers to code or parts of the codebase.
  Everything is in domain language.
- [x] C6 every behavior change the refactor goal causes is in **Behavior changes**, approved or
  rejected by the user, and every answer marked B or C comes from an approved one.
- [x] C7 every domain change comes from an approved behavior change.

**Fixed while checking (OQ1 to OQ7 answers, 2026-11-25):** The answers only shape the Refactor
goal: what goes in `VizArchitect.Domain.Common`, who references it, what the container holds, what
`AddVizArchitectCore` takes, how the boundary is kept, and where the app's test fakes live. OQ1's
answer put the error types in the Api, which the value types in `VizArchitect.Domain.Common`
couldn't throw; that raised OQ7, which moved them to `VizArchitect.Domain.Common`. No behavior
change, breakdown answer or domain change came from the answers.

**Fixed while checking (first pass):** the "may not" answer added `VizArchitect.Domain.Common` to
the Refactor goal; the open details of what goes in it became OQ1 and OQ2. No behavior change was found: error
messages are written by Core's rules and keep their wording.
