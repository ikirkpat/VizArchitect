# D4: Where are the "calls", "inherits" and "implements" links kept?

## Decision (2026-11-28)

**With the generated contents.** `BuildUnitCode.Links` holds the "calls", "inherits" and
"implements" links that start in that build unit. See [with-contents.md](with-contents.md).

## What this decision is solving

Generating finds links between types and members (request 3), often thousands per build unit. They
differ from today's hand-made links: they're replaced as a whole on every refresh (1.6), can't be
made or removed by hand (3.8), a "calls" link may join a member to itself (OQ13), and the far end may
be missing in the other build unit, shown as a stand-in with a mismatch warning (5.2).

| Current state | Where |
|---|---|
| Every link is in one list, `SoftwareSystem.Integrations` | `src/Core/VizArchitect.Core/Systems/SoftwareSystem.cs` |
| Adding a link checks both ends exist, differ, the one-per-pair rule, and loops with a search over every link | `src/Core/VizArchitect.Core/Systems/SoftwareSystem.Integrations.cs` (`RequireLinkIsAllowed`, `Reaches`) |
| An item can't be linked to itself | `SoftwareSystem.Integrations.cs:151` (`RequireEndsDiffer`) |
| 006 kept links between systems in the same list, since DRY ruled out a second list of the same thing | `specs/006-world-view-external-systems/architecture/system-architecture.md` |

## What's fixed

- An `Integration` record names its ends with `LinkEnd`, which gains a code end (owner build unit
  or external package, plus the node's key).
- "Source reference" links found from project references stay in `SoftwareSystem.Integrations`,
  marked as found in code, since they join build units like the hand-made ones (OQ18).
- Whether a link is mismatched is worked out when read (its far end isn't in that build unit's
  contents), never saved, so a refresh of the other build unit clears it on its own.

## The question

> "Do code links live with each build unit's generated contents, or in the one shared list of
> links with a 'found in code' mark?"

## Why it matters

`docs/conventions/code-style.md` asks for DRY; `docs/architecture/modules/VizArchitect.Core.md`
says every link rule is checked in `SoftwareSystem`. Both options keep one `Integration` type; they
differ in where the records sit and which rules run on them.

## Options

| Option | File | Summary |
|---|---|---|
| With the generated contents | [with-contents.md](with-contents.md) | `BuildUnitCode.Links` holds the links that start in that build unit. A refresh swaps them with the nodes. Hand-link rules don't run on them. |
| In the shared list | [shared-list.md](shared-list.md) | All links stay in `SoftwareSystem.Integrations` with `IsFromCode`. A refresh removes and re-adds that build unit's code links; the rules branch on `IsFromCode`. |

## Recommendation

**With the generated contents.** The links come and go with the nodes they start from, so a refresh
is one swap, and the hand-link rules (both ends exist, no self links, loop search over every link)
don't need exceptions for code. It's the same `Integration` record either way, so nothing is
written twice. "In the shared list" is the better choice if you expect people to soon be able to
edit or annotate code links by hand like other links.
