# D1: How should the system find a build unit or package directly, when its lists keep changing?

## Decision (2026-12-14)

**A. Lookup on the system, dropped on change** ([system-lookup.md](system-lookup.md)).

## What this decision is solving

Before it can look up a code item, the system has to find the item's owner, which is a build unit
or a package. Today it does that by going through lists one item at a time. The request says this
search should become direct too (answered in `request.md`).

| Today | Where |
|---|---|
| Finds a build unit by going through every component's build units | `src/Core/VizArchitect.Core/Systems/SoftwareSystem.Code.cs:155` |
| Finds a package by going through every package | `SoftwareSystem.Code.cs:146` |
| `SoftwareSystem` is mutable: its `components` and `externalPackages` lists change in about 20 places | `SoftwareSystem.cs:16`, `SoftwareSystem.Code.cs:22`, writes in `SoftwareSystem.cs`, `.Code.cs`, `.Planning.cs`, `.CodeMoves.cs`, `.Plans.cs` (`Copy`) |
| `Component`, `BuildUnit`, `BuildUnitCode` and `ExternalPackage` never change once built; a change makes a new one | `Component.cs:61`, `ExternalPackage.cs:60` |
| Sizes on MiRead: 3 components, 13 build units, 119 packages, up to 4,922 code items in one build unit | `sample_systems/MiRead` |

## What's fixed no matter which option is picked

- The code item search inside an owner becomes a direct lookup by key, held by the owner itself
  (`BuildUnitCode`, `ExternalPackage`). That part is settled; D2 only decides when it's built.
- `CodeNodeOf` and `CodeNodesOf` keep their signatures and answers.
- When two code items share a key, the first one is still found.

## The question

> "Should `SoftwareSystem` keep its own lookup from owner to code, dropped whenever its components
> or packages change, or should only the parts that never change hold lookups?"

## Why it matters

`SoftwareSystem` is mutable. Any lookup it holds goes stale if one of its many list writes forgets
to drop it, and a stale lookup would show old code. The Core module doc only allows remembered
answers on things that "never change once built" (`docs/architecture/modules/VizArchitect.Core.md`,
`PlannedSystem.StatusOf` and `CodeIndex`). Both options follow the conventions: option A by
routing every write through one place, option B by only adding lookups to parts that never change.

## Options

| Option | File | Summary |
|---|---|---|
| A. Lookup on the system, dropped on change | [system-lookup.md](system-lookup.md) | `SoftwareSystem` builds an owner-to-code lookup the first time it's needed. All writes to `components` and `externalPackages` go through two private methods that drop it. Both searches become direct. |
| B. Lookups only in parts that never change | [immutable-parts.md](immutable-parts.md) | `Component` holds a lookup of its build units by id. Finding the component (3 to scan) and the package (119 to scan) stays a list search. |

## Recommendation

**A.** It gives what the request asked for: both searches become direct, including the 119
packages. Routing every write through two methods means a new write can't skip dropping the
lookup without going around them. While a plan is laid over the system, each change drops the
lookup and the next search rebuilds it. That costs about one search over the owners, the same as
today, so it's never slower. B is the better choice if you'd rather have no remembered state on
the mutable `SoftwareSystem` at all, and accept that package lookups stay list searches.
