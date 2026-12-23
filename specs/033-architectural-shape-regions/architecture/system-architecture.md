# System architecture: Organize the map by architectural shape, with regions

```mermaid
flowchart LR
  Architect([Architect]) --> Desktop
  Agent([Agent]) --> Cli
  subgraph Desktop[VizArchitect.App.Desktop CHANGED]
    View["View menu NEW item: Architectural Shape View"]
    Levels["Map levels CHANGED: draw regions; opened region NEW"]
    Menus["Region menus, dialogs, palette entry NEW"]
    Math["Map/ NEW: region outline, turning, handles, drops, tones"]
  end
  subgraph Cli[VizArchitect.App.Cli CHANGED]
    Reg["region group NEW"]
    Link["link CHANGED: region ends, D5"]
    Show["map show CHANGED: regions, world"]
  end
  subgraph Api[VizArchitect.Core.Api CHANGED]
    Writes["Region writes and checks NEW"]
    CodeMap["CodeMapFor CHANGED: ShowsRegions, D1"]
  end
  subgraph Core[VizArchitect.Core CHANGED]
    Sys["Systems: Region, placements, nesting NEW"]
    Cat["Integration catalog: 2 patterns NEW"]
    Maps["CodeMaps: RegionPlacer NEW"]
    Plan["Planning: region and placement entries NEW, D2"]
    Store["Storage CHANGED: regions/, format 12"]
  end
  Common["VizArchitect.Domain.Common CHANGED: RegionColor, RegionShape"]
  Pkg["Avalonia.Controls.ColorPicker NEW package, D4"]
  SF[("System folder CHANGED: + regions/#lt;id#gt;.json")]
  PF[("Plan files: region entries")]
  Desktop --> Api
  Cli --> Api
  Desktop -.-> Pkg
  Api -. implemented by .-> Core
  Api --> Common
  Core --> Common
  Store --> SF
  Store --> PF
```

No new services, projects or data stores. One new package, and one new folder in the system folder.

**Nuances**

- **Core decides, the desktop draws.** Core works out which regions show, which nodes are in them and
  where lines end. Pixels, outlines and turning stay in the desktop, since box sizes depend on text.
- **View off means today's map.** `ShowsRegions` is off by default, so callers that don't ask see no
  difference.
- **Ask first, then write.** Writes return nothing here, so what a change would drop comes from a check
  read before it. The desktop asks with it; the command-line app reports it. The write works out the
  same list again with the same rule, so it's right even if the system changed in between.
- **One write per gesture.** Dragging, resizing and turning happen on screen. Core is called once, on
  release, so it's one plan step and one confirmation.
- **Regions always stay with the system**, even when code artifacts are kept on each machine. A
  placement whose node isn't on this machine is kept and not shown.
- **"Depends on" from a collapsed region** is worked out in the catalog's roll-up. Region points stay on
  regions only, and nothing rolled up is saved.

**Assumptions to confirm** (small readings of the request, not architecture)

- While the view is off, Find leaves regions out.
- A code item sits in a namespace and also in a folder or file. "Inside a placed node" covers both.
- A region holding only nodes this machine doesn't have shows on its home level, as an empty one does.
- `region add` uses the System level when no `--level` is given.
- Remove from Region takes a node out of all regions, even when its region is nested in another.

**Risks to check early**

- The ring and brightness slider from the color picker package haven't been tried in this app.
- Map speed with many regions hasn't been measured. Add a level with regions to the performance tests.

## Decisions

| ID | Question | Write-up | Status |
|---|---|---|---|
| D1 | How does a map level get its regions? | [region-layer-source](decisions/region-layer-source/question.md) | Decided: A. In the code map |
| D2 | How does a plan record changes to a region? | [plan-region-entries](decisions/plan-region-entries/question.md) | Decided: A. Placements on their own |
| D3 | What is a region's saved position measured from? | [saved-position-basis](decisions/saved-position-basis/question.md) | Decided: A. From the surrounding region |
| D4 | Where does the custom color picker come from? | [color-picker](decisions/color-picker/question.md) | Decided: A. Avalonia's package |
| D5 | Which commands connect regions in the command-line app? | [cli-region-commands](decisions/cli-region-commands/question.md) | Decided: A. The link commands |

## Completion checks

- [x] C1 every action in the `mich-request` outcome has a flow chart, except the actions a
  deferred decision affects.
- [x] C2 every domain concept those actions touch is in a class diagram or ER diagram.
- [x] C3 every endpoint in a flow chart is in its service's API contract, and every endpoint in an
  API contract is in a flow chart.
- [x] C4 every `docs/architecture/` change the design implies is in the architecture doc changes.
- [x] C5 the design follows `docs/conventions/` and `docs/architecture/`, except where a decided
  decision chose otherwise.
- [x] C6 no decision is deferred.

**Fixed while checking:**

- C2: components, build units, code items, external systems, packages, package groups, plans, comments,
  the edit lock and map tabs were missing from the class diagrams; added.
- C3: the changed `find`, `system show` and `comment` commands had no flow; added to
  [vizarchitect-app-cli/flows/show-regions.md](vizarchitect-app-cli/flows/show-regions.md).
- D4's write-up said Core owns the lighter and darker tones. Only the desktop draws them, so they moved
  to its `Map/` classes.
