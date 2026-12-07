# D2: Where does a plan keep the code links that start in code moved into an external package?

## Decision (2026-12-07)

Decided: A. Package links.

## What this decision is solving

A plan can move a type or member into an external package even when it uses the system's own code
(request OQ8, OQ11). Its "calls", "inherits" and "implements" links then start inside the package.
Today only a build unit can hold code links, so the plan's shown copy has nowhere to put them, and
a link the plan adds from that item would be refused.

| Today | Where |
|---|---|
| A build unit's generated contents hold its nodes and the code links that start in it | `src/Core/VizArchitect.Core/Systems/BuildUnitCode.cs:42`, `:45` |
| An external package holds only its touched nodes, no links | `src/Core/VizArchitect.Core/Systems/ExternalPackage.cs:38` |
| `AllLinks()` reads the system's saved links plus every build unit's code links | `src/Core/VizArchitect.Core/Systems/SoftwareSystem.Code.cs:34` |
| A planned code link must start in a build unit's code | `src/Core/VizArchitect.Core/Systems/SoftwareSystem.Planning.cs:190-192` |
| Code links are re-pointed by walking every build unit's links | `src/Core/VizArchitect.Core/Systems/SoftwareSystem.Planning.cs:477` |

## Fixed whatever is picked

- Only the plan's shown copy ever has such links. The actual state's packages still come only from
  generation and have none; nothing about packages is saved differently.
- Every reader (`CodeIndex`, `CodeMapBuilder`, `MethodFlowBuilder`, Find, the loop check) gets them
  through `AllLinks()`.
- A link starting in a package doesn't count toward the build-unit loop check (request OQ4).

## The question

> "Does an external package get its own list of code links, like a build unit's; do the links stay
> in the build unit they were in before the move; or does the system keep one separate list of
> package code links?"

## Why it matters

The VizArchitect.Core module doc defines `BuildUnitCode` as holding "the code links that start in
it", and the rule "the source node is in that build unit" is checked in `SetBuildUnitCode`. Where
these links live decides whether that rule still holds, and how many places re-point, re-home and
read links.

## Options

| Option | File | Summary |
|---|---|---|
| A. Package links | [package-links.md](package-links.md) | `ExternalPackage` gets `Links`, empty unless a plan puts code in it. `AllLinks()` adds them. |
| B. Stay where they were | [stay-in-old-build-unit.md](stay-in-old-build-unit.md) | Links that start in moved code stay in the old build unit's list, wherever their source goes. |
| C. System list | [system-list.md](system-list.md) | `SoftwareSystem` keeps one list of planned code links that start in package code. |

## Recommendation

**A.** It keeps the rule "a link lives with the code it starts in" true for both build units and
packages, so moving code always moves its links with it, the same way in both directions. B would
avoid touching `ExternalPackage`, but it breaks that documented rule and leaves a build unit
holding links that aren't its own, which re-homing on a second move would have to untangle. C
would be better only if packages should stay plain records forever.
