# Architecture doc changes

No new or removed service, module, data store, external system or test suite. Three module docs
change.

## `docs/architecture/modules/VizArchitect.CodePort.md`

**Project layout — the project root:** after the list of records the read result holds, add:
"`CodeNodeInfo.Details` (optional) is a member's details in its language's planning-help fields,
read from the code, so a member from the code can be planned from them."

## `docs/architecture/modules/VizArchitect.CodePort.Net.md`

**Project layout — Small helpers:** add `MemberDetails` after `NodeNames`: "`MemberDetails` (a
member's `parameters` lines and `returnType`, in `PlannedParameter`'s form, for
`SymbolReader.MemberNode`)".

**Conventions** (after "Names shown come from `NodeNames`…"): add: "Every member read carries its
`parameters` (one `[ref|out|in|params ]type name[ = default]` line each, types as `NodeNames` shows
them) and `returnType` (its return type, `void` left out, or its type), named by
`CSharpPlanningHelp`'s field constants. Each line must parse with `PlannedParameter.Parse`, and a
member's details must give back its key through `CSharpPlanningHelp.KeyFor`."

## `docs/architecture/modules/VizArchitect.Core.md`

**Project layout — `ApiAdapters/`** (the `OpenSystemApi.ApplyEdit` sentence): after "a planned code
node takes its key and shown name from the language's planning help (`PlanningHelpFinder.KeyFor`,
`NameFor`)" add ", and `EditCodeNode` asks for them only when the edit changes the node's name,
kind label or a detail; otherwise it keeps them". After "`SystemMapper` and `CodeMapMapper` fill
`PlanStatus`" add "; `CodeMapMapper` also gives each code box its node's `Description` and
`Details`".

**Project layout — `CodeMaps/`:** add: "Each code node's box carries the node's description and
details (`CodeMapBox.Description`, `Details`), so the apps start an edit from them."

**Project layout — `Storage/`:** "`CodeNodeFileDocument` holds a type's or member's `file` and
`line`." becomes "`CodeNodeFileDocument` holds a type's or member's `file` and `line`, and a
member's `details`."

**Conventions — saved formats** (after "A code node's `file` and `line` are optional…"): add: "A code
node's `details` are optional and left out when empty; nodes saved before they existed load without
them (format version 10 unchanged). A build unit gets them at its next refresh; nothing marks or
checks a build unit read before then ([decision D2](../../../specs/bugs/005-method-edit-renames-method/architecture/decisions/older-reads/question.md))."
