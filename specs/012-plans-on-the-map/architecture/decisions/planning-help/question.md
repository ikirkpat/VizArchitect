# D4: Where does a language's planning help come from?

## Decision (2026-12-01)

**B. Separate `ICodePlanningHelp` port.**

## What this decision is solving

When a planner adds a code item (namespace, folder, file, type, member), the palette and details
panel must offer the kinds and extra details that item's language has, such as a C# type being a
class, interface or record, or a member's parameters and return type (request 3.2.2, product notes
Q9 and G5). A planned item also needs a code key that the real code would get once it's built, so
a later refresh can match it.

| Today | Where |
|---|---|
| The language port has one job, reading code | `src/Core/VizArchitect.CodePort/ICodeAdapter.cs:22` |
| Core uses every registered adapter, picked by the build unit's adapter ID | `src/Core/VizArchitect.Core/Generating/GenerationRun.cs` |
| The C# adapter makes code keys (doc-comment IDs, `folder:`, `file:`) | `src/Adapters/VizArchitect.CodePort.Net/CodeKeys.cs:19` |
| The C# adapter knows its kind labels (class, record, …) | `src/Adapters/VizArchitect.CodePort.Net/CSharpKindLabels.cs` |

## What's fixed no matter which option

- The help is language-neutral data: for each `CodeNodeKind` that can be planned, the kind labels
  the language offers (such as "class", "interface", "record"), and the detail fields each kind
  has (name and type of field: text, or a list of text). Core turns it into an Api DTO
  (`PlanningHelpDto`) per build unit.
- The language's adapter makes a planned item's code key from its parent's key, kind and name.
- A build unit with no adapter set gets plain help: the `CodeNodeKind` names as labels and only a
  name and description.

## The question

> "Should planning help be part of the language adapter's one port, or a second port the adapter
> also implements?"

## Why it matters

The [CodePort doc](../../../../../docs/architecture/modules/VizArchitect.CodePort.md) defines the
port Core reads code through; the product notes (Q9) say "an adapter reads code and also helps with
planning in its language". [Code Style](../../../../../docs/conventions/code-style.md) asks for
S.O.L.I.D., which includes keeping interfaces small.

## Options

| Option | File | Summary |
|---|---|---|
| A. On `ICodeAdapter` | [on-code-adapter.md](on-code-adapter.md) | `ICodeAdapter` gains `PlanningHelp` and `KeyFor(parentKey, kind, name)`. Every adapter must provide both. |
| B. Separate `ICodePlanningHelp` port | [separate-port.md](separate-port.md) | A second port in `VizArchitect.CodePort`, matched to its adapter by `AdapterId`. An adapter without one gets plain help. |

## Recommendation

**A. On `ICodeAdapter`.** The product says reading and planning help are both the adapter's job,
Core already finds the right adapter for a build unit, and an adapter without help would make
planned keys that never match its real ones. B would be better if outside authors were expected to
ship read-only adapters, since it lets planning help be optional.
