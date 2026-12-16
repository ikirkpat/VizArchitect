- **Verdict**: valid
- **Severity**: high — any edit under a plan to a method, constructor, indexer or operator from the code that has parameters (even a description-only edit) quietly renames and re-keys it in the plan. It happens in both the command-line app and the desktop app, it puts wrong data in a saved plan, and since 027 it also wrongly marks every caller, the lines into the member and every use of it in method flows as modified. The rename has likely been there since members became editable under a plan; 027 made it much more visible.

# Root Cause

## Found

Yes

## Summary

Two gaps together cause it. First, the map boxes Core gives the apps never carry an item's
description or details, so both apps start every edit from a blank description and no details,
even for a member the plan added. Second, a member read from the code carries no details at all: its parameters and return type are only in its
shown name (`DisplayText(string, string)`) and its key, never as the `parameters` and `returnType`
details that the C# planning help builds names and keys from. When a planner edits such a member,
both apps send the member's current (empty) details with the edit, and the edit rebuilds the
member's name and key from them. With no parameters, the C# help names it `DisplayText()` and keys
it `M:…DisplayText`. That new name (and ID) go into the plan as changes, and because a name or ID
change counts as a signature change, every caller, line and flow step that uses the member is
marked modified.

## Detailed Explanation

**1. Members read from the code have no details.** `ReadMapping.cs:58` builds each read member with
`new CodeNode(key, kind, kindLabel, name, namespaceParent, folderParent, spot, flow: methodFlow)`,
passing no details, so `CodeNode.Details` is the empty dictionary (`CodeNode.cs:43`). Nothing in
`src/Adapters/VizArchitect.CodePort.Net` sets details on read code. The parameter types exist only
inside the read name (`DisplayText(string, string)`) and the key
(`M:MiRead.Business.DisplayFormatting.DisplayText(System.String,System.String)`).

**2. Both apps send those empty details with every edit.**
- Command-line app: `CodeCommands.cs:235–249` starts from `current.Details` (empty) and overlays only
  the `--detail` values given. With only `--description`, details stay empty.
- Desktop app: the details panel fills the Parameters field from `box.Details` (empty), and
  `PlanItemDetailsViewModel.DetailValues()` (`PlanItemDetailsViewModel.cs:448–453`) drops blank
  fields, so `EditCodeNode` is sent empty details there too. Confirmed by a throwaway test on the
  desktop panel (see Attempt 2): a description-only edit of `DisplayText(string, string)` sends
  exactly the call the command-line app sends.

**3. The edit rebuilds the name and key from the details.** `OpenSystemApi.EditCodeNode`
(`OpenSystemApi.cs:653–676`) calls `planningHelp.NameFor(…, name, details)`. For C#,
`CSharpPlanningHelp.NameFor` (`CSharpPlanningHelp.cs:84–95`) reads the parameters only from the
`parameters` detail and calls `PlannedNames.Of`, which strips the name to its base (`DisplayText`)
and adds the parameter list built from the details: `DisplayText()`. Because that differs from the
current name, `ChangesItsKey` (`OpenSystemApi.cs:1039–1044`) is true and `KeyFor` rebuilds the key,
again with no parameters.

Proven with a throwaway test against the real C# help (deleted afterwards):

```text
NameFor(Member, "«method»", "DisplayText(string, string)", {})
  Expected: "DisplayText(string, string)"
  Actual:   "DisplayText()"

KeyFor(T:MiRead.Business.DisplayFormatting, Member, "«method»", "DisplayText(string, string)", {}, [])
  Expected: "M:MiRead.Business.DisplayFormatting.DisplayText(System.String,System.String)"
  Actual:   "M:MiRead.Business.DisplayFormatting.DisplayText"
```

**4. The plan keeps the new name and ID.** `CodeNodeFields` (`OpenSystemApi.cs:1091–1120`) sends Id,
Name, Description, KindLabel and Parent. `PlanEditor.FoldEdit` (`PlanEditor.cs:131–138`) keeps only
the fields that differ from the actual state, which are the new description, the new name
`DisplayText()` and the new ID. That is the "plan records a new name" in the symptoms; the ID
change is there too but isn't something the user sees directly.

**5. The name/ID change counts as a signature change.** `SignatureRule.IsSignatureField`
(`SignatureRule.cs:56–69`) always counts Id and Name. `ChangeFollowers` (`ChangeFollowers.cs:28–35`)
then marks every link ending at the member, each link's source (`Compose`), and every flow step that
uses the member: the yellow `Compose` box, the yellow line into `DisplayFormatting`, and the 38
modified steps.

**How this explains each symptom:**

| Symptom | Explained by |
|---|---|
| Plan records the new name `DisplayText()` as well as the description | Steps 3–4 |
| `Compose` box and the line from `Compose` to `DisplayFormatting` shown as modified | Step 5 (link source and link) |
| All 38 steps using `DisplayText` in `Compose`'s flow shown as modified | Step 5 (flow steps using the member) |
| Change list shows only `DisplayFormatting` as modified | A member's changes are listed under its type; followers have no entry of their own |
| Reverting the method's change puts everything back | The followers are worked out from the entry each time, so they go with it |

**Every caller or only some?** (open in `symptoms.md`.) Every caller. `ChangeFollowers` marks every
link ending at the member and every flow step using it, with no filter. Checked with the
command-line app (Attempt 2): `DisplayText` has two callers, and both `Compose` methods and both
lines into `DisplayFormatting` are marked modified.

**The ID changes too.** The saved plan's entry for the method (Attempt 2) holds
`"id": "M:MiRead.Business.Formatting.DisplayFormatting.DisplayText"`, `"name": "DisplayText()"` and
the description, so the plan re-keys the member as well as renaming it.

**Link to bug 006 (interpretation, not tested).** Bug 006 looks like the same gap seen from the
other side. Typing the parameters back stores a `parameters` detail (`string text`,
`string fallback`), but the read member has no such detail, so `FoldEdit` still sees a difference
and keeps the change. Fixing how members from the code carry their parameters may fix 006 too, or
change what its fix needs.

**The boxes never carry details or descriptions (found in Attempt 3).** `CodeBoxDto` has
`Description` and `Details` (`CodeBoxDto.cs:45-46`), but nothing in `src` sets them: `CodeMapBox`
has no such fields (`CodeMapBox.cs:27-42`) and `CodeMapMapper.ToDto` (`CodeMapMapper.cs:140-158`)
leaves them out. Both apps read them from the box: the command-line app's `code edit` through
`CodeBoxes.WithRef` (`current.Description`, `current.Details`), the desktop panel through
`MapBoxViewModel.Details` / `.Description` (`PlanItemDetailsViewModel.ShowCode`). Seen in the
command-line app: after the description-only edit, the map box for the method has no `description`
in its output. So even once members from the code carry their parameters, the apps would not see
them, and an edit of a member the plan added also drops its parameters and description.

## Suspected Code Paths

- `src/Core/VizArchitect.Core/CodeMaps/CodeMapBox.cs:27-42` — a box has no description or details.
- `src/Core/VizArchitect.Core/ApiAdapters/CodeMapMapper.cs:140-158` — `CodeBoxDto` is built without `Description` and `Details`, so the apps always get null.
- `src/Apps/VizArchitect.App.Desktop/ViewModels/PlanItemDetailsViewModel.cs:291-301` — `ShowCode` fills the panel from the box's (empty) description and details.

- `src/Core/VizArchitect.Core/Generating/ReadMapping.cs:58` — builds read members with no details, so their parameters and return type exist only in the name and key.
- `src/Core/VizArchitect.Core/Systems/CodeNode.cs:43` — no details means the empty dictionary.
- `src/Apps/VizArchitect.App.Cli/Commands/CodeCommands.cs:235-249` — `code edit` sends the current (empty) details, plus any `--detail` given.
- `src/Apps/VizArchitect.App.Desktop/ViewModels/PlanItemDetailsViewModel.cs:430-453` — the desktop panel sends only non-blank detail fields, which are empty for a read member.
- `src/Core/VizArchitect.Core/ApiAdapters/OpenSystemApi.cs:653-676` — `EditCodeNode` rebuilds the shown name from the details, and the key when the name changes.
- `src/Core/VizArchitect.Core/ApiAdapters/OpenSystemApi.cs:1039-1044` — `ChangesItsKey` sees the new name and asks for a new key.
- `src/Adapters/VizArchitect.CodePort.Net/CSharpPlanningHelp.cs:69-101` — `NameFor` and `KeyFor` read parameters only from the `parameters` detail.
- `src/Adapters/VizArchitect.CodePort.Net/PlannedNames.cs:43-58` — strips the name to its base and rebuilds the parameter list from the details: `DisplayText()`.
- `src/Core/VizArchitect.Core/Planning/PlanEditor.cs:113-152` — `FoldEdit` keeps the fields that differ from the actual state: description, name and ID.
- `src/Core/VizArchitect.Core/Planning/SignatureRule.cs:42-69` — a name or ID change always counts as a signature change.
- `src/Core/VizArchitect.Core/Planning/ChangeFollowers.cs:28-35` — marks the callers, lines and flow steps of a member with a signature change.

## Root Cause Checklist

- [x] It's a cause, not a symptom: it explains *why* the bug happens, not just *what* happens
- [x] It's backed by evidence: a code path, log line, stack trace, screenshot, or failing test
- [x] It explains every symptom in `symptoms.md` (the Actual Behavior, and why it differs from the Expected Behavior)
- [x] It fits the Reproduction Steps in `symptoms.md`

## Investigation

### Attempt 1 — 2026-12-16

Read the command-line app's `code edit`, the desktop details panel, `OpenSystemApi.EditCodeNode`, the
C# planning help, `PlanEditor.FoldEdit`, `SignatureRule` and `ChangeFollowers`. Found that members
read from the code carry no details, so the edit rebuilds the name and key with no parameters.
Proved it with a throwaway test in `tests/Adapters/VizArchitect.CodePort.Net.IntegrationTests`
calling the real `CSharpPlanningHelp.NameFor` and `KeyFor` with the read name and no details (results
above); the test was deleted afterwards. Did not run the apps: the desktop app's behavior and "every
caller" are concluded from the code.

### Attempt 2 — 2026-12-16

Checked the two open questions in the running apps, for `/mich-clarify-request`.

- **Every caller (command-line app).** On a copy of the MiRead sample in the session scratchpad,
  started a plan and ran `code edit` on `DisplayText(string, string)` with only `--description`,
  using a fresh build of the command-line app. (A first run used an older Release build from before
  027 and showed no callers marked; that run was thrown out.) Scoped into each of the method's two
  callers, `LegacyReadingPlanDocumentComposer` and `ReadingPlanDocumentComposer`: in both, the
  `Compose` box and its line to `DisplayFormatting` are `modified`. The saved plan entry holds the
  new ID `M:MiRead.Business.Formatting.DisplayFormatting.DisplayText`, the name `DisplayText()` and
  the description.
- **Desktop app.** This session can't drive the desktop window, so with the user's agreement ran a
  throwaway test on the desktop details panel's own logic with a fake system (deleted afterwards):
  selected a method box as the map gives one from the code (name `DisplayText(string, string)`, no
  details), changed only the description and applied. The panel sent `EditCodeNode` with the name
  `DisplayText(string, string)` and empty details, the same call that the command-line run above
  shows Core turning into `DisplayText()`.

### Attempt 3 — 2026-12-16

While designing the fix, traced how a member's details reach the apps. `CodeBoxDto.Description`
and `CodeBoxDto.Details` exist but are never set anywhere in `src` (searched for every use of
`Details` and for named `Description:` / `Details:` arguments): `CodeMapBox` has no such fields and
`CodeMapMapper.ToDto` doesn't pass them. Checked with the command-line app on the scratchpad copy of
MiRead: the edited method's box in `map show` has no `description`. This is a second, independent
cause: both apps start every edit from a blank description and no details. Added it to the Summary,
Detailed Explanation and Suspected Code Paths.
