# Answers and failures

Every `vizarchitect` command prints one answer: a JSON object on standard output. This page
explains its shape, every result, every kind of failure, and the exit codes. Some commands also
write a log to standard error while they run (`code generate` and `code refresh-all` write their
progress there); it's never part of the answer.

`describe` gives the same facts for one command at a time: its `result` shape, its
`resultFields` (each field's meaning) and its `failures`.

## The answer

A command that worked:

```json
{ "ok": true, "result": { ... } }
```

A command that failed:

```json
{ "ok": false, "error": { "kind": "rule", "message": "Another component already has the ID \"billing\"." } }
```

- Field names are camelCase.
- A field with no value is left out. In the shapes below, `?` marks a field that can be left out.
- Dates and times are ISO 8601 with an offset, such as `2026-12-01T10:00:37.3486599-05:00`.
- `error.message` is written for the reader, in the same words the desktop app would show.
- `error.lock` is there only for a `locked` failure.
- `planId` and `planFile` are there only when the command ran under a plan (see [Plans](#plans)).

The one exception is `vizarchitect man` without `--json`, which prints the man page's roff text
and nothing else. Its failures are still JSON answers.

`--text` prints the same content as indented `name: value` lines, for a person at the terminal.
Agents should leave it off.

## Exit codes

| Code | Means | `error.kind` |
|---|---|---|
| 0 | The command worked. | none |
| 1 | The command failed. | `rule`, `folder`, `locked` or `disk` |
| 2 | The command line itself is wrong. | `usage` |

## Failure kinds

| Kind | What causes it | What to do next |
|---|---|---|
| `usage` | The command line is wrong: an unknown command or option, a missing argument, or text such as a scope or ID that can't be read. | Fix the command line. Check it with `describe`. |
| `folder` | The system file can't be opened: it isn't a `.vas` file, isn't there, or has another `.vas` file beside it; or, without `--system`, the current folder holds no `.vas` file or several, or a `.vap` plan file given names a system file that isn't there; or the folder can't be read. | Check `--system`, or run the command in the system folder. |
| `rule` | A change breaks one of the product's rules: an ID already in use, an item that doesn't exist, a link its pattern doesn't allow, or a folder that already holds a system (a `.vas` file). | Nothing was saved. Read `error.message`; it says which rule. Fix the input and try again. |
| `locked` | Another app holds the system's edit lock. | Nothing was saved. Read `error.lock` (below). If it's your own session, pass its token with `--session` or `VIZARCHITECT_SESSION`. If it's the desktop, wait for its user to save or discard. See [guides/edit-lock.md](guides/edit-lock.md). |
| `disk` | A file couldn't be read or written. | Check the path and its permissions, then try again. |

A `locked` failure:

```json
{
  "ok": false,
  "error": {
    "kind": "locked",
    "message": "The command-line app is editing this system (since 10:00).",
    "lock": {
      "holder": "cli-session",
      "since": "2026-12-01T10:00:37.3412284-05:00",
      "machine": "build-box"
    }
  }
}
```

| Field | Meaning |
|---|---|
| `lock.holder` | Which app holds it: `desktop`, `cli-session` (an agent's session) or `cli-command` (one change command, just while it runs). |
| `lock.since` | When it was taken. |
| `lock.machine` | The machine it was taken on. |

Which failures each command can give:

| Commands | Failures |
|---|---|
| `describe`, `man` | `usage`, `disk` |
| Reads: `system show`, every `list`, `link targets`, `find`, `patterns list`, `code-location show`; and `code-location pick`, `unlock` | `usage`, `folder`, `disk` |
| `plan show`, `plan copy` | `usage`, `folder`, `disk`, `rule` (no plan with that ID; for `plan copy`, also a file already at the target without `--overwrite`) |
| `map show` | `usage`, `folder`, `disk`, `rule` (`--diffs-only` with no plan open: "Diffs only needs an open plan.") |
| `flow show` | `usage`, `folder`, `disk`, `rule` (no flow for the member, its code needs refreshing, or `--diffs-only` with no plan open: "Diffs only needs an open plan.") |
| `package-group show`, `region show` | `usage`, `folder`, `disk`, `rule` (no group or region with that ID) |
| Changes: `system edit`, `plan start`, every `add`, `edit`, `move`, `remove` and `revert`, `package-group join` and `leave`, `region place`, `take-out`, `arrange` and `share-equally`, `code generate`, `code refresh-all`, `code-location set` | `usage`, `folder`, `disk`, `rule`, `locked` |
| `system create` | `usage`, `disk`, `rule` |
| `lock` | `usage`, `folder`, `disk`, `locked` |
| Comments: every `comment` command | `usage`, `folder`, `disk`, `rule` (no plan open, a blank message, a thread, note, box or line named that isn't in the plan, or a note that isn't yours). Never `locked`: comments take no edit lock. |

A build unit whose code can't be read is **not** a failure: `code generate` and
`code refresh-all` still work, and the build unit's `codeProblem` says why.

For a `typescript` build unit, `codeProblem` is one of these:

| `codeProblem` | Means |
|---|---|
| `<path> wasn't found. Check the build unit's code path.` | Nothing is at the code path. |
| `<path> isn't a TypeScript project. Point the code path at the project's folder, its package.json or its tsconfig.json.` | The code path is a file that isn't a `package.json` or `tsconfig*.json`. |
| `<path> holds no TypeScript project: it has no tsconfig.json or package.json. Point the code path at the project's folder.` | The code path is a folder with neither file. |
| `Node.js wasn't found. Install Node.js and make sure the node command is on the PATH, then read the code again.` | The `node` command couldn't be started. |
| `<project> couldn't be loaded: <reason> Check that Node.js is installed and the project's packages have been installed (such as with npm install).` | The project couldn't be read, such as `These packages in package.json aren't installed: react.` |

## Text forms

Scopes, boxes and link ends are written as text, the same way going in and coming out. A `key`,
`level`, `item`, `source` or `target` a command prints can be passed straight back to
`map show --scope`, `--open`, `link add` or `link targets`.

| Form | Names |
|---|---|
| `world` | The world view: the open system and the external systems (scopes only). |
| `system` | The open system. |
| `component:<id>` | A component. |
| `build-unit:<component>/<id>` | A build unit. |
| `package:<name>@<version>` | An external package a build unit uses. |
| `node:<owner>#<code key>` | A namespace, folder, file, type or member inside a build unit or package, such as `node:build-unit:orders/api#N:VizArchitect`. |
| `region:<id>` | A region: a scope, a box, or a link end. |
| `external-system:<id>` | An external system (link ends, comments and `region` commands). |
| `package-group:<id>` | A package group (plan change entries only). |
| `package-in-group:<package name>` | A package's place in a package group (plan change entries only). |
| `node-in-region:<box>` | A node's place in a region (plan change entries only). |
| `link:<source>-><target>` | A link, by its two ends in the forms above (plan change entries only). |
| `<member> step <key>` | A step in a member's method flow: the member as a `node:` box, and the step's key as `flow show` prints it (plan change entries only). Pass the two parts to `flow revert <member> <step>`. |
| `line:<pattern id>:<from box>-><to box>` | A line on the map, by the ID of the pattern it follows (as `patterns list` gives it) and its two boxes in the forms above (comments only). |

## Results

### `{}`

`component remove`, `build-unit remove`, `external-system remove`, `link remove`, `code remove`,
`package remove`, `package-group remove`, `package-group leave`, `region take-out`, `flow add`, `flow edit`,
`flow move`, `flow remove`, every `revert` but `plan revert`, `comment add`, `comment reply`,
`comment edit`, `comment remove` and `unlock` have nothing to report. Run `flow show` to
see a flow step change.

### System details

`system show`, `system create`, `system edit`.

```text
{ id, name, description?, lastRefreshedAt?, codeLocation?, codeArtifacts, codeArtifactsFolder? }
```

| Field | Meaning |
|---|---|
| `id` | Its ID. |
| `name` | Its name. |
| `description` | Its description, if any. |
| `lastRefreshedAt` | When Refresh All last ran, if ever. |
| `codeLocation` | Where its code is on this machine (the code location in use), if set. |
| `codeArtifacts` | Where its code artifacts (what's read from its code, and its package groups) are saved: `machine` (this machine only) or `systemFiles` (its system folder). Picked in the desktop app. |
| `codeArtifactsFolder` | This machine's folder for them, only when `codeArtifacts` is `machine`. |

### Components and external systems

`component list` gives `{ components: [...] }`; `component add` and `edit` give
`{ component: {...} }`. External systems are the same with `externalSystems` and
`externalSystem`.

```text
{ components: [{ id, name, description? }] }
{ component: { id, name, description? } }
```

| Field | Meaning |
|---|---|
| `components` | Every component, in the system's order. |
| `component` | The component as it is now. |
| `id` | Its ID. |
| `name` | Its name. |
| `description` | Its description, if any. |

### Build units

`build-unit list`, `code generate` and `code refresh-all` give `{ buildUnits: [...] }`;
`build-unit add` and `edit` give `{ buildUnit: {...} }`.

```text
{ buildUnits: [{ componentId, id, name, description?, codePath?, languageAdapter?, lastGeneratedAt?, codeProblem? }] }
```

| Field | Meaning |
|---|---|
| `componentId` | The ID of the component holding it. |
| `id` | Its ID, unique within its component. |
| `name` | Its name. |
| `description` | Its description, if any. |
| `codePath` | Where its code is, relative to the code location, if set. |
| `languageAdapter` | The ID of the language adapter that reads its code, if set (`csharp` or `typescript`). |
| `lastGeneratedAt` | When its code was last read, if ever. |
| `codeProblem` | Why its code couldn't be read the last time, if it couldn't. |

### Links

`link list` gives `{ links: [...] }`; `link add` gives `{ link: {...} }`.

```text
{ links: [{ source, sourcePoint, target, targetPoint, pattern, patternId, isFromCode }] }
```

| Field | Meaning |
|---|---|
| `source` | The item it starts at, written as `link add` takes it. |
| `sourcePoint` | The ID of the source integration point. |
| `target` | The item it ends at, written as `link add` takes it. |
| `targetPoint` | The ID of the target integration point. |
| `pattern` | The name of the integration pattern it follows. |
| `patternId` | The ID of that pattern, as `link add --pattern` takes it. |
| `isFromCode` | Whether it was found in code, rather than made by hand. Only links made by hand can be removed. |

### Package groups

`package-group list` gives `{ packageGroups: [...] }`; `package-group show`, `add`, `edit` and
`join` give `{ packageGroup: {...} }`.

```text
{ packageGroups: [{ id, name, description?, packages }] }
{ packageGroup: { id, name, description?, packages } }
```

| Field | Meaning |
|---|---|
| `packageGroups` | Every package group, in the order they were made. |
| `packageGroup` | The package group as it is now. |
| `id` | Its ID. |
| `name` | Its name. |
| `description` | Its description, if any. |
| `packages` | The names of the packages in it. Can be empty: a group stays when its last package leaves. |

A package (from `package add` and `package edit`) also carries `group`: the ID of the package group
it's in, left out when it's in none.

The `rule` failures the `package-group` commands give:

| `error.message` | When |
|---|---|
| `There's no package group with the ID "<id>".` | No group has that ID. |
| `Another package group already has the ID "<id>".` | `add` or `edit` gives an ID another group has. |
| `Another package group is already named "<name>".` | `add` or `edit` gives a name another group has. Capitals don't matter. |
| `A name is required.` | The name is empty or only spaces. |
| `A package group needs at least one package.` | `add` is given no package. |
| `There's no external package named "<name>".` | A package name matches no external package. |
| `Open a plan first: only a plan has changes to revert.` | `revert` without a plan. |
| `The plan doesn't change this item or anything inside it.` | `revert` with nothing to revert. |

### Regions

`region list` gives `{ regions: [...] }`; `region show`, `add` and `share-equally` give
`{ region: {...} }`; `region edit`, `place` and `arrange` also say what the change `dropped`; and
`region remove` gives what it removed.

```text
{ regions: [{ id, name, description?, shape?, hollow, color, parent?, isSubRegion, surroundedBy?, middle?, regions,
              nodes: [{ box, name, isOnThisMachine }],
              levels: [{ level, x?, y?, rotation?, width?, height?, middleWidth?, middleHeight?, order?, share? }],
              links }] }
{ region: { ... }, dropped: { placements: [{ box, name, region }], links, surroundings: [{ outer, inner }] } }
{ removedRegions: [id], removedLinks: [link] }
```

| Field | Meaning |
|---|---|
| `id`, `name`, `description` | Its ID, name and description, if any. |
| `shape` | `rectangle`, `circle`, `oval`, `triangle`, `hexagon` or `octagon`. Left out for a sub-region, which is shaped by its parent. |
| `hollow` | Whether it has an empty middle, where it can surround another region. |
| `color` | Its color, as `#RRGGBB`. |
| `parent` | The ID of the region it's in, if any. |
| `isSubRegion` | Whether it's a part its parent is divided into. |
| `surroundedBy`, `middle` | The IDs of the region right around it, and of the one it surrounds, if any. |
| `regions` | The IDs of the regions right inside it. |
| `nodes` | The nodes placed in it, in the order they were placed: `box`, `name`, and `isOnThisMachine` (a code item isn't until its code is read on this machine). |
| `levels` | How it's arranged by hand on each map level. A field left out is automatic. |
| `levels.level` | The map level, as `map show --scope` takes it. |
| `levels.x`, `levels.y` | Its center, from the center of its parent region, if any. |
| `levels.rotation` | How far it's turned clockwise, in degrees. |
| `levels.width`, `levels.height` | Its size before it's turned. |
| `levels.middleWidth`, `levels.middleHeight` | The size of its hollow middle. |
| `levels.order`, `levels.share` | A sub-region's place among its parent's, from 1, and the part of its parent it takes up, from 0 to 1. |
| `links` | The connections that start or end at it, as `link list` prints them. |
| `dropped.placements` | The nodes that left their own regions, since they're now inside something that's in one: `region` is the one each was in. `build-unit move`, `package-group join` and `code move` give the same as `droppedPlacements`. |
| `dropped.links` | The connections removed, since a region can't be connected to one it's in. |
| `dropped.surroundings` | The regions that left another's hollow middle: `inner` left `outer`. |
| `removedRegions` | The IDs of the regions removed: the one asked for, then those nested in it. |
| `removedLinks` | The connections removed with them. |

The `rule` failures you're most likely to meet:

| `error.message` | When |
|---|---|
| `There's no region with the ID "<id>".` | No region has that ID. |
| `Another region already has the ID "<id>".` | `add` or `edit` gives an ID another region has. |
| `Another region is already named "<name>".` | `add` or `edit` gives a name another region has. Capitals don't matter. |
| `"<name>" is inside "<holder>", which is in the region "<region>". Take "<holder>" out of the region first.` | `place` names something inside a node that's already in a region. |
| `"<name>" isn't hollow, so it can't surround a region.` | `--middle-of` names a solid region. |
| `"<name>" is already surrounded by another region.` | The region is already in a hollow one's middle. |
| `One of these regions is inside the other, so they can't be connected.` | `link add` between a region and one it's in. |

### Link targets

`link targets`.

```text
{ targets: [{ item, pairs: [{ targetPoint, pattern }], refusedReason? }] }
```

| Field | Meaning |
|---|---|
| `targets` | Every item the link could end at, and whether it can. |
| `targets.item` | The item, written as `link add` takes it. |
| `targets.pairs` | The target points and patterns the link could use; none when it's refused. |
| `targets.pairs.targetPoint` | The target integration point's ID. |
| `targets.pairs.pattern` | The integration pattern's ID. |
| `targets.refusedReason` | Why the item can't be the target, if it can't. |

### Map level

`map show`.

```text
{ scope, path: [{ name, scope }],
  boxes: [{ key, kind, name, ownership, canOpen, isOpen, children: [...], code?: { file?, path?, line?, problem? }, hasLeftOutNeighbors?,
            region?: { shape?, hollow, color, middle?, order?, share?, x?, y?, rotation?, width?, height?, middleWidth?, middleHeight? } }],
  lines: [{ from, to, pattern?, count, isRollUp, breakdown: [{ pattern, count, below: [...] }], mismatch?, isMissingReference }] }
```

| Field | Meaning |
|---|---|
| `scope` | The scope shown. |
| `path` | The steps down to it, from the system. Empty at the system and component levels. |
| `path.name` | The step's name. |
| `path.scope` | The scope it opens. |
| `boxes` | The boxes on the level. |
| `boxes.key` | The box, written as `map show --open` and `--scope` take it. |
| `boxes.kind` | What kind of item it is, such as `«component»`, `«build unit»`, `«namespace»` or `«class»`. |
| `boxes.name` | Its name. |
| `boxes.ownership` | Whose it is: `viewed` (inside the scope), `otherOwned` (elsewhere in the system) or `external` (a package). |
| `boxes.canOpen` | Whether it has contents to open. |
| `boxes.isOpen` | Whether it's shown open, with its contents inside it. |
| `boxes.children` | The boxes inside it, when it's open, in the same shape. |
| `boxes.code` | Where its code is, to open it in an editor: on a build unit whose code path is a file, a code file, a type or a member. Left out on boxes with no code to open. |
| `boxes.code.file` | The full path of its file on this machine. Left out when there's a problem. |
| `boxes.code.path` | Its file as a path inside the system's code location, the same on every machine. |
| `boxes.code.line` | The line of its name in that file, starting at 1. Only on types and members. |
| `boxes.code.problem` | Why its code can't be opened: no code location set on this machine, the file isn't there, or its build unit needs refreshing first. |
| `boxes.hasLeftOutNeighbors` | Whether a box joined to it by a line was left out. Only with `--diffs-only`. |
| `boxes.region` | On a region's box, its look: its shape and color, and how it's arranged on this level, with the fields as under [Regions](#regions). |
| `lines` | The lines between the boxes. |
| `lines.from`, `lines.to` | The boxes it starts and ends at. |
| `lines.pattern` | The name of the pattern it follows, if any. |
| `lines.count` | How many links it stands for. |
| `lines.isRollUp` | Whether it rolls up links with an end inside a closed box. |
| `lines.breakdown` | What its links follow, for a rolled-up line: `pattern`, `count`, and `below` (the patterns they rolled up from, in the same shape). |
| `lines.mismatch` | Why its far end wasn't found, if it wasn't: the other build unit, its name, and when its code was last read. |
| `lines.isMissingReference` | Whether code uses a build unit that no saved link references. |

### Method flow

`flow show`.

```text
{ member, path: [{ name, scope }],
  root: { path, copyKey, kind, name, text?, uses?, classBox?, branches: [{ label?, nodes: [...] }],
          loopsBackTo?, isCollapsed, code?, step?, hasLeftOutNeighbors? },
  classBoxes: [{ id, label, type }] }
```

| Field | Meaning |
|---|---|
| `member` | The member the flow starts at, written as code boxes are. |
| `path` | The steps down to the member, as `map show` gives them. |
| `path.name` | The step's name. |
| `path.scope` | The scope it opens. |
| `root` | The node for the member, with the flow below it. Every node below has the same shape. |
| `root.path` | Where the node is in the flow shown, such as `0.0.1`. |
| `root.copyKey` | The same for every node that stands for the same thing, such as each use of one member. |
| `root.kind` | What kind of node it is: `method`, `member-use`, `decision`, `loop`, `try-block`, `exit`, `inner-function` or `arrow-back`. |
| `root.name` | Its name. |
| `root.text` | A decision's or loop's condition, or an exit's keyword. Left out otherwise. |
| `root.uses` | The member or type a member use uses, written as code boxes are. Left out on other kinds. |
| `root.classBox` | The ID of the class box the node sits in. Left out when it's in none. |
| `root.branches` | The branches below the node: a decision has one per condition, ending with `else`. |
| `root.branches.label` | What leads into the branch, such as a condition or `else`. Left out with none. |
| `root.branches.nodes` | The nodes in the branch, in order. |
| `root.loopsBackTo` | On an arrow back, the path of the node further up it points to. |
| `root.isCollapsed` | Whether the node's branches are hidden: a used member's own flow isn't shown here; run `flow show` on its `uses` to walk into it. |
| `root.code` | Where its code is, as on a `map show` box. |
| `root.step` | The step's key in its member's flow, as `flow edit`, `move`, `remove` and `revert` take it. Left out on nodes that aren't steps. |
| `root.hasLeftOutNeighbors` | Whether a node next to it was left out. Only with `--diffs-only`. |
| `classBoxes` | The boxes for the types whose members the flow uses. |
| `classBoxes.id` | The box's ID, as the nodes' `classBox` names it. |
| `classBoxes.label` | The type's name with where it lives. |
| `classBoxes.type` | The type, written as code boxes are. |

### Found items

`find`.

```text
{ items: [{ name, kind, context, place, level? }] }
```

| Field | Meaning |
|---|---|
| `items` | The items found, best match first. |
| `items.name` | Its name. |
| `items.kind` | What kind of item it is. |
| `items.context` | The names holding it, from its component down; for a region, those of the regions around it. |
| `items.place` | Where it is from the scope looked at: `currentLevel`, `insideCurrentLevel` or `elsewhereInSystem`. |
| `items.level` | The map level it's a box on, if it's on one; pass it to `map show --scope`. |

### Patterns and points

`patterns list`.

```text
{ patterns: [{ id, name }], points: [{ itemKind, sourcePoints: [{ id, name }] }] }
```

| Field | Meaning |
|---|---|
| `patterns` | The built-in integration patterns, in catalog order. |
| `patterns.id` | Its ID, as `link add --pattern` takes it. |
| `patterns.name` | Its name. |
| `points` | The source points on each kind of item that has any. |
| `points.itemKind` | The kind of item, such as `buildUnit`. |
| `points.sourcePoints` | Its source points: `id` (as `link add` and `link targets` take it) and `name`. |

### Code location

`code-location show`, `set` and `pick`.

```text
{ inUse?, machine?, shared?, picked? }
```

| Field | Meaning |
|---|---|
| `inUse` | The code location in use, as a full path, if there's one. |
| `machine` | The code location kept on this machine only, if set. |
| `shared` | The code location shared with the system, relative to its folder, if set. |
| `picked` | Which one this machine picked: `machine` or `shared`, if either. |

### Threads

`comment list` and `comment show`.

```text
{ threads: [{ id, on: [target], inside?, insideWorld?, author: { name, isAgent }, replyCount, lastReplyBy? }] }
{ thread: { id, on: [target], inside?, insideWorld?, notes: [{ id, author: { name, isAgent }, writtenAt, editedAt?, text }] } }
```

| Field | Meaning |
|---|---|
| `id` | The thread's ID (`t-…`), which `comment show`, `reply`, `edit` and `remove` take. |
| `on` | Each box and line the comment is on that's in the plan now, written as `comment add` takes them. Empty for a thread inside a box or the world view. |
| `inside` | For a thread inside a box, the box. Left out otherwise. |
| `insideWorld` | `true` for a thread inside the world view. Left out otherwise. |
| `author` | `comment list` only: who wrote the comment. `name` is a git email or login name; `isAgent` is `true` when it was written from the command line. |
| `replyCount` | `comment list` only: how many replies the thread has. |
| `lastReplyBy` | `comment list` only: who wrote the last reply, as `author`. Left out when there are none. |
| `notes` | `comment show` only: every note, comment first. |
| `notes.id` | The note's ID (`n-…`), which `comment edit` and `remove` take. |
| `notes.author` | Who wrote it, as `author`. |
| `notes.writtenAt` | When it was written. |
| `notes.editedAt` | When it was last edited. Left out when it never was. |
| `notes.text` | The note's text, in Markdown. |

### Session

`lock`.

```text
{ session, since }
```

| Field | Meaning |
|---|---|
| `session` | The session's token: pass it with `--session`, or set it in `VIZARCHITECT_SESSION`. |
| `since` | When the session took the edit lock. |

### Man page

`man --json` gives `{ page }`; `man --install` gives `{ installedTo, manPath }`.

| Field | Meaning |
|---|---|
| `page` | The man page's roff text. |
| `installedTo` | The installed page's full path. |
| `manPath` | The man folder it's in; add it to `MANPATH` if `man vizarchitect` doesn't find the page. |

### Describe

`describe`.

```text
{ commands: [{ path, description, arguments: [{ name, isRequired, description }], options: [...],
               result, resultFields: [{ name, meaning }], failures: [{ kind, when }] }],
  docs: { manPage, folder }, planFields: [{ name, meaning }] }
```

| Field | Meaning |
|---|---|
| `commands` | Every command, in the order the app holds them. |
| `commands.path` | What to type, such as `component add`. |
| `commands.arguments`, `commands.options` | Its arguments (in order) and options, each `{ name, isRequired, description }`. |
| `commands.result` | The shape of the result it prints. |
| `commands.resultFields` | Each field of its result and what it means. A field inside a list or object is named by its path, such as `components.id`. |
| `commands.failures` | Each kind of failure it can give, and when. |
| `docs.manPage` | How to open the man page once `vizarchitect man --install` has run. |
| `docs.folder` | The full path of this docs folder. |
| `planFields` | The fields a plan adds to every answer and item: `planId`, `planFile`, `planStatus`, `planProblem`. |

## Plans

With `--plan <id|path>` or `VIZARCHITECT_PLAN` set (and no `--no-plan`), every command but the
`plan` commands runs under that plan. An ID names the plan with that ID in the plans folder; a
value ending in `.vap` is a plan file anywhere. With a `.vap` file and no `--system`, the command
opens the system the plan file names, and fails as `folder` if that system file isn't there. A
`plan` command names its plan as its first argument instead, the same two ways. Reads show the
system as planned; changes go into the plan, and the system itself is left alone. See
[guides/plans.md](guides/plans.md).

```json
{ "ok": true, "planId": "add-payments", "planFile": "/home/me/systems/shop/plans/add-payments.vap", "result": { ... } }
```

| Field | Where | Meaning |
|---|---|---|
| `planId` | The answer | The plan the command ran under. |
| `planFile` | The answer | The full path of the plan's file, which may be outside the system folder. |
| `planStatus` | Each item read | What the plan does to it: a list of `new`, `removed`, `modified`, `renamed`, `moved` or `unchanged`, such as `["renamed", "moved"]`. |
| `planProblem` | Each item read | Why its change no longer lines up with the system, such as `This already exists in the code.` Left out when it does. |

`plan list` gives a list of plans, `plan show`, `start`, `edit` and `revert` give one plan with
its change tree, `plan remove` gives the plan it deleted, and `plan copy` gives the copy:

```text
[{ id, title, file?, recent }]
{ id, title, description?, links: [url], createdAt, updatedAt, file?, recent, changes: [{ ... }] }
{ id, file? }
{ id, title, file, systemFile }
```

| Field | Meaning |
|---|---|
| `id` | The plan's ID. |
| `title` | Its title. |
| `description` | Its description, if any. |
| `links` | Links to related work. |
| `createdAt`, `updatedAt` | When it was started and last changed. |
| `file` | The full path of its file; left out before the system's first save. For `plan copy`, the copy's file. |
| `recent` | `true` for a plan file outside the plans folder, listed from this machine's recent plans. |
| `changes` | Its change tree (below). |
| `systemFile` | `plan copy` only: the full path of the system file the copy names. |

A change in `plan show`'s `changes` tree:

```text
{ item, kind, name, planStatus, what?, planProblem?, level?, children: [ ... ] }
```

| Field | Meaning |
|---|---|
| `item` | The item, in its [text form](#text-forms); a link is `link:<source>-><target>`, and a flow step is `<member> step <key>`. Pass it to its group's `revert`. |
| `kind` | Its kind label, such as `«component»` or `«class»`. |
| `name` | Its name as planned. |
| `planStatus` | As above. |
| `what` | What a rename or move was from, such as `renamed from Sales`. |
| `planProblem` | As above. |
| `level` | The `map show --scope` that shows it; left out for the system and external systems. |
| `children` | The changes inside it. The tree follows the map: system, components, build units, namespaces or folders, types. A member's change shows on its type, a removed box without what's inside it, a link under the box its source is drawn in, a package put in a group (`package-in-group:`) under its `package-group:` change, and a node put in a region (`node-in-region:`) under its `region:` change. |

A command marked **Plan only** in [commands.md](commands.md) fails as `rule` without a plan.
