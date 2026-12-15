# Architecture doc changes

No new services, modules or test suites. `services.md`, `service-level-diagram.md`,
`external-dependencies.md` and the desktop and CLI component docs don't change.

## `modules/VizArchitect.Core.md`

- **Editing (line 127–128).** After "Its ports come in one `OpenSystemPorts` record." add: "The
  ports also carry the `PlanningHelpFinder` (`PlanningHelp`, null for none), which `OpenSystem` turns
  into the `SignatureRule` it builds `PlannedView` with."
- **Planning (lines 165–174).** After "A code link with no entry whose ends moved is "moved", and the
  old owner is "modified" as well as the new one." add:
  "What follows a removal or a signature change is never saved: `PlannedSystem` works it out
  (`ChangeFollowers`, built once per planned system) from the entries and the shown system. A link
  is removed when anything at either end's chain is removed (its source's, as before, or its
  target's), and a flow step when its used member or anything holding it is; the item's own entry
  wins, so an added link or step stays new. A member's `Changed` entry is a signature change when
  `SignatureRule` finds `id`, `name`, `kindLabel`, or a `detail.` field the member's language help
  marks `IsSignature` (a package's code has none); then every link ending at the member, each such
  link's source (the caller) and each flow step using the member is "modified", unless it's new or
  removed. Followers ripple "modified" up like any change, but aren't entries: the change tree
  doesn't list them, and they go when their cause is reverted or edited back to the code
  ([decision D1](../../../specs/027-links-follow-changes/architecture/decisions/follow-marks/question.md),
  [decision D2](../../../specs/027-links-follow-changes/architecture/decisions/signature-fields/question.md))."
- **Planning (line 170, `OverlayMerge.Build`).** After "The result is a `PlannedSystem`" add "(given
  an optional `SignatureRule`, `NamesOnly` by default: only the open plan's view reads statuses, so
  only `OpenSystem` passes the language help)".
- **Planning (lines 173–174).** After "`PlanningHelpFinder` picks a build unit's `ICodePlanningHelp`
  by adapter ID, or plain help." add "`SignatureRule` uses it to tell a member's signature fields
  from the rest."
- **Testing (lines 757–761).** In the `Planning/` bullet add `ChangeFollowersTests` and
  `SignatureRuleTests` after `PlannedSystemTests`, and after "`FakeCodePlanningHelp` stands in for a
  language's help." add "(its member details can be marked `IsSignature`)".

## `modules/VizArchitect.CodePort.md`

- **Planning port (lines 47–51).** After "(each `CodeNodeKind`'s labels and detail fields" add ", each
  detail field saying whether it's part of a member's signature (`CodeDetailField.IsSignature`), so a
  plan's change to it marks the member's callers".

## `modules/VizArchitect.CodePort.Net.md`

- **Planning (line 48).** After "`CSharpPlanningHelp` with the helpers for code that isn't written
  yet" add "(its member details, `parameters` and `returnType`, are both signature fields)".
