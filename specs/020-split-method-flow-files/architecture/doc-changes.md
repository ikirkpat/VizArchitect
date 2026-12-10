# Architecture doc changes

Only `docs/architecture/modules/VizArchitect.Core.md` changes. No service, data store, external
system or integration changes, so `services.md`, `service-level-diagram.md`,
`external-dependencies.md` and the component docs stay as they are.

## `modules/VizArchitect.Core.md`

**Project layout → `Storage/`**: replace "`CodeNodeFileDocument` holds a type's or member's `file`
and `line`, and a member's `flow` (`FlowFileDocument`, `FlowStepFileDocument`,
`FlowBranchFileDocument`); `BuildUnitCodeFileDocument` holds `hasFlows`." with:

> `CodeNodeFileDocument` holds a type's or member's `file` and `line`. A member's method flow is a
> file of its own, `FlowFileDocument` (its `member` key and `steps`, with `FlowStepFileDocument`
> and `FlowBranchFileDocument`), named by `FlowFileNames.NameOf`; `CodeFiles.FlowDocumentsOf`
> gives a build unit's flow files. `BuildUnitCodeFileDocument` holds `hasFlowFiles`, which a code
> file written before flows had their own files doesn't have.

**The system folder: one JSON file per item** — after "one `code/<component-id>.<build-unit-id>.json`
per generated build unit," add:

> one `flows/<component-id>.<build-unit-id>/` folder per generated build unit holding one
> `<Type>.<Member>-<hash>.json` per member with a method flow (the readable part is the key's last
> two dotted parts in safe characters, cut to 60; the hash is the first 12 hex characters of the
> key's SHA-256), so no file grows with a build unit's flows
> ([decision D1](../../../specs/020-split-method-flow-files/architecture/decisions/flow-file-names/question.md),
> [decision D2](../../../specs/020-split-method-flow-files/architecture/decisions/flow-folder-layout/question.md)).
> It's the only kind folder with a subfolder per owner, so a build unit's flows are cleared as one.

and add `FlowsFolderName` to the list of file-name constants.

Replace "Both JSON classes use `JsonSerializerDefaults.Web` (camelCase names) with
`WriteIndented = true` and `IndentSize = 2`." with:

> Both JSON classes use `JsonSerializerDefaults.Web` (camelCase names). Files people read and
> review (the system file, component, build unit, external system, package group and plan files,
> and `JsonCodeLocationSettings`' file) use `WriteIndented = true` and `IndentSize = 2`. **Exception:**
> the files written from reading code (code, flow and external package files) use
> `CompactJsonOptions`: no indenting, and `null`s and empty lists left out, so they stay small
> enough to push to GitHub
> ([decision D3](../../../specs/020-split-method-flow-files/architecture/decisions/compact-shape/question.md)).

In the `FormatVersion` bullet, change "now `9`, which has both `package-groups/` and method flows:
flows on code nodes, `hasFlows` on code files" to:

> now `10`, which keeps each member's flow in `flows/` with `hasFlowFiles` on code files. Version
> 9 folders have flows on code nodes and `hasFlows` on code files: they still open, but their
> flows are skipped and each build unit reads as not refreshed until it's refreshed. Version 9
> has both `package-groups/` and method flows,

**Each edit is a change object** — after "`GenerateCodeChange` writes the code file of each build
unit it read," add:

> (writing `ItemRef.ForBuildUnitCode` writes its flow files, deletes its stale ones, and writes the
> code file last; deleting it deletes its `flows/` folder, then the code file)

## `test-suites/performance-tests`

No doc change. Implementation adds a timing test for loading the MiRead copy and saving its biggest
build unit's code, with targets set from today's measured times, so the "not noticeably slower"
requirement is checked. `sample_systems/MiRead` must be refreshed in the new layout first.
