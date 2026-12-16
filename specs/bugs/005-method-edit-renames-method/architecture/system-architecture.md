# System architecture: Editing a member from the code keeps its signature (bug 005)

```mermaid
flowchart LR
  Architect([Planner]) --> Desktop
  Agent([Agent]) --> Cli
  subgraph Desktop[VizArchitect.App.Desktop unchanged]
    DP[details panel: fills fields from the box's description and details]
  end
  subgraph Cli[VizArchitect.App.Cli unchanged]
    CE[code edit: starts from the box's description and details]
  end
  subgraph Api[VizArchitect.Core.Api unchanged]
    Box[CodeBoxDto.Description, .Details: now filled]
  end
  subgraph Core[VizArchitect.Core CHANGED]
    MB[CodeMaps/CodeMapBox + CodeMapBuilder: description, details CHANGED]
    MM[ApiAdapters/CodeMapMapper: passes them to the DTO CHANGED]
    ED[ApiAdapters/OpenSystemApi.EditCodeNode: rebuilds name and key only on a change CHANGED]
    RM[Generating/ReadMapping: keeps read details CHANGED]
    CF[Storage/CodeFiles + CodeNodeFileDocument: details CHANGED]
    PE[Planning/PlanEditor.FoldEdit unchanged]
  end
  subgraph Port[VizArchitect.CodePort CHANGED]
    NI[CodeNodeInfo + Details CHANGED]
  end
  subgraph Net[VizArchitect.CodePort.Net CHANGED]
    SR[SymbolReader.MemberNode CHANGED]
    MD[MemberDetails NEW]
    PH[CSharpPlanningHelp unchanged]
  end
  Desktop --> Api
  Cli --> Api
  Api -. implemented by .-> Core
  SR --> MD
  SR --> NI --> RM --> CF
  MB --> MM --> Box
  ED --> PH
  ED --> PE
```

No new services, projects or test projects. The code files gain one optional field per member; the
format version doesn't change.

**Nuances**

- **Two causes, two fixes.** (1) Map boxes never carried an item's description or details, so both
  apps started every edit from blanks. `CodeMapBox` gains `Description` and `Details`, filled from the
  node for every code box, and `CodeMapMapper` passes them to the `CodeBoxDto` fields that already
  exist. This also stops an edit of a member the plan added from dropping its parameters and
  description. (2) Members read from the code had no details (D1).
- **Read and saved (D1).** The C# reader adds `parameters` and `returnType` to each member it reads,
  in the planning help's own format, through a new `MemberDetails` helper next to `NodeNames`:
  - `parameters`: one line per parameter, `[ref|out|in|params ]type name[ = default]`, types as
    `NodeNames` shows them (`string`, `IReadOnlyList<string>`), for methods, constructors, indexers
    and operators that have parameters; absent when there are none.
  - `returnType`: a method's or operator's return type (`void` left out), or a property's, indexer's,
    field's, constant's or event's type; absent for constructors and enum values.
  `PlannedParameter.Parse` must read every line `MemberDetails` writes; a test pins that each
  written line gives back the same key through `CSharpPlanningHelp.KeyFor`.
- **Package members too.** `TargetResolver` builds package members through the same `MemberNode`,
  so they carry details as well, saved in the external package files. Harmless: nothing plans
  package code.
- **Saved compactly.** `CodeNodeFileDocument.Details` is optional and left out when empty, like
  `file` and `line` were added: older code files load with no details, no version bump.
- **Edit rebuilds only on a change.** `OpenSystemApi.EditCodeNode` compares what it's given (name,
  kind label, details) with the member **before** asking the help for a name. Nothing changed →
  it keeps the member's name and key and folds only the other fields (description, parent). Anything
  changed → as today: `NameFor` and, when the name, label or details differ, `KeyFor`. `ChangesItsKey`
  takes the given name, not the help's.
- **Bug 006 follows.** Editing a member back to its code's parameters now gives the same `parameters`
  text, name and ID as the actual member, so `PlanEditor.FoldEdit` drops them as it does any field
  equal to the actual state. No change there.
- **Older reads (D2).** No check: build units read before the fix have no member details until
  refreshed by hand. A description-only edit is still safe for them (the edit-rebuilds-only-on-a-
  change rule).

## Actions and their flows

| Request action | Flow |
|---|---|
| 1, 1.1–1.5 Change a member from the code (both apps) | [core/flows/edit-member.md](core/flows/edit-member.md) |
| 1.1, 1.2 (where the parameters come from) Read a build unit | [core/flows/read-members.md](core/flows/read-members.md) |
| 2 See affected callers | Unchanged: [027 change-signature](../../../027-links-follow-changes/architecture/core/flows/change-signature.md). It now sees a signature field only when the planner changed one. |
| 3 Revert the edit | Unchanged: Revert Change drops the entry; nothing new. |

## Decisions

| ID | Question | Write-up | Status |
|---|---|---|---|
| D1 | Where do a member's parameters and return type from the code come from? | [member-details-source](decisions/member-details-source/question.md) | Decided: A. Read and save |
| D2 | How does Core know a member was read before members kept their parameters? | [older-reads](decisions/older-reads/question.md) | Decided: neither, no check (user) |

## Completion checks

- [x] C1 every action in the `mich-request` outcome has a flow chart, except the actions a deferred decision affects.
- [x] C2 every domain concept those actions touch is in a class diagram or ER diagram.
- [x] C3 every endpoint in a flow chart is in its service's API contract, and every endpoint in an API contract is in a flow chart.
- [x] C4 every `docs/architecture/` change the design implies is in the architecture doc changes.
- [x] C5 the design follows `docs/conventions/` and `docs/architecture/`, except where a decided decision chose otherwise.
- [x] C6 no decision is deferred.

Fixed while checking: the first draft only saved member details (D1), which the apps would never
have seen; added the box description and details (`CodeMapBox`, `CodeMapMapper`) as a fixed part of
the design (C1, root cause Attempt 3). Actions 2 and 3 don't change, so they point at the existing
flows instead of new ones (C1). No endpoint (no `IOpenSystem` member) is added or changed, so
there's no API contract (C3). Added the Core, CodePort and CodePort.Net module doc lines (C4).
