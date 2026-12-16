# D2: How does Core know a member was read before members kept their parameters?

## Decision (2026-12-16)

Neither option: no check. The user: "Don't build any infrastructure for this. I can just remember to refresh MiRead. No one else is using this app yet since we aren't at MVP." Build units read before the fix have no member details until refreshed by hand; nothing records or checks that.

## What this decision is solving

OQ4: a change to the name, kind, parameters or return type of a member whose build unit was read
before the fix is refused, asking for a refresh. Core needs to tell such a member from one that just
has no parameters (a parameterless method keeps no `parameters` detail, since compact code files
leave empty values out).

| Today | Where |
|---|---|
| A build unit's code says whether it was read with method flows | `src/Core/VizArchitect.Core/Systems/BuildUnitCode.cs:35-40` (`HasFlows`) |
| Saved as `hasFlowFiles` on the code file | `src/Core/VizArchitect.Core/Storage/BuildUnitCodeFileDocument.cs:17` |
| Method flows refuse with "Refresh this build unit to see its method flows." | `src/Core/VizArchitect.Core/Flows/MethodFlowBuilder.cs:18, 69-85` |
| The system file's format version, now 10 | `JsonSystemFolderStore.FormatVersion` |

## Fixed no matter which option

- The refusal is a `DomainRuleException` from `OpenSystemApi.EditCodeNode`, with its reason in a
  constant, shown by both apps as they show any refused edit.
- A description-only change (no change to name, kind or any detail) is never refused.
- A package's members are never refused: packages have no planning help.

## The question

> "Is 'read before members kept their parameters' recorded per build unit's code, or worked out
> from the system folder's format version?"

## Why it matters

The Core module doc already records "read before method flows" per build unit (`HasFlows`) and
bumps the format version only when the folder's layout changes. Following one of those keeps the
two "needs a refresh" checks alike.

## Options

| Option | File | Summary |
|---|---|---|
| A. A flag on the build unit's code | [build-unit-flag.md](build-unit-flag.md) | `BuildUnitCode.HasMemberDetails`, saved as `hasMemberDetails` on the code file, set by every read from now on. |
| B. Format version 11 | [format-version.md](format-version.md) | Bump the system file's format version; build units in folders loaded at 10 or lower count as not refreshed until refreshed. |

## Recommendation

**A.** It's exactly how `HasFlows` works, it's per build unit (a refresh of one build unit is
enough), and it needs no version bump for an additive field, matching how `file` and `line` were
added. B is better only if the team wants every new saved field to bump the version.
