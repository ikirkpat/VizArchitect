# Command reference

Every `vizarchitect` command, in the order `describe` lists them. Each entry says what the command
does, what it takes, what it prints, how it can fail, and gives a real example.

How to read the entries:

- **Takes:** arguments in `<angle brackets>` are required. Options marked **required** must be
  given. Every command also takes `--system <file>` (the system file, `<id>.vas`; defaults to the
  one `.vas` file in the current folder) and `--text` (readable text for a person instead of
  JSON). `system create`, `describe` and `man` don't take `--system`.
- **Prints:** the result's shape. See [answers-and-failures.md](answers-and-failures.md) for what
  each field means, or run `describe`.
- **Fails with:** the failure kinds it can give. See
  [answers-and-failures.md](answers-and-failures.md#failure-kinds) for what each one means and
  what to do.
- An item's ID uses `a-z`, `0-9` and `-`, and starts with a letter.
- Every change saves straight away. Change commands take `--session <token>` (default:
  `VIZARCHITECT_SESSION`); without a session, the change holds the edit lock only while it runs.
  See [guides/edit-lock.md](guides/edit-lock.md). The `comment` commands are the exception: they
  write straight to the plan file, take no edit lock and no `--session`.
- Every command also takes `--plan <id|path>` (default: `VIZARCHITECT_PLAN`) and `--no-plan`. An
  ID names the plan with that ID in the system's plans folder; a value ending in `.vap` is a plan
  file anywhere, and with no `--system` it opens the system that file names. Under a plan, reads
  show the system as planned and changes go into the plan; the answer carries `planId` and
  `planFile` (the plan's full file path), and each item read carries `planStatus` (and
  `planProblem` when its change no longer lines up). Commands marked **Plan only** fail as `rule`
  without a plan. The `plan` commands are the exception: they ignore `VIZARCHITECT_PLAN`, name
  their plan as an argument, and fail as `usage` if given `--plan`. See
  [guides/plans.md](guides/plans.md).

The examples run in a system folder called `shop`, holding `shop.vas`, so they leave out
`--system`.

## Help

### `describe`

Lists every command, with its arguments, options, result shape, what each result field means, and
the failures it can give. Also says where these docs are. Needs no system folder.

- **Takes:** nothing.
- **Prints:** `{ commands: [{ path, description, arguments, options, result, resultFields, failures }], docs: { manPage, folder } }`
- **Fails with:** `usage`, `disk`.
- **Use it:** to check a command's exact options before calling it.

```console
$ vizarchitect describe
{ "ok": true, "result": { "commands": [ { "path": "describe", ... }, ... ],
  "docs": { "manPage": "man vizarchitect", "folder": "/opt/vizarchitect/docs" } } }
```

### `man`

Prints the man page. Needs no system folder.

- **Takes:** `--json` (print the page inside the usual answer), `--install` (copy the page into
  `$XDG_DATA_HOME/man/man1`, default `~/.local/share/man/man1`, so `man vizarchitect` opens it;
  needs no admin rights).
- **Prints:** the page's roff text, not JSON. With `--json`: `{ page }`. With `--install`:
  `{ installedTo, manPath }`.
- **Fails with:** `usage`, `disk` (as a JSON answer, even without `--json`).
- **Use it:** `--json` when you want the page as a JSON string; `--install` once per machine.

```console
$ vizarchitect man --install
{ "ok": true, "result": { "installedTo": "/home/me/.local/share/man/man1/vizarchitect.1", "manPath": "/home/me/.local/share/man" } }
```

## System

### `system show`

Shows the system's details.

- **Takes:** nothing.
- **Prints:** `{ id, name, description?, lastRefreshedAt?, codeLocation?, codeArtifacts, codeArtifactsFolder? }`.
  `codeArtifacts` says where the code artifacts are saved: `machine` (only in this machine's
  `codeArtifactsFolder`) or `systemFiles` (in the system folder). It's picked in the desktop app. For the
  system's plans and a plan's changes, use `plan list` and `plan show`.
- **Fails with:** `usage`, `folder`, `disk`.

```console
$ vizarchitect system show
{ "ok": true, "result": { "id": "shop", "name": "Shop", "description": "The online shop", "codeArtifacts": "machine", "codeArtifactsFolder": "/home/me/.local/share/VizArchitect/code-artifacts/shop" } }
```

### `system create <folder>`

Creates a system and saves it straight into a folder that's empty or doesn't exist yet. Its system
file is named after its ID (`--id shop` writes `shop.vas`). Takes no edit lock.

- **Takes:** `<folder>` (the new system's folder), `--id` **required**, `--name` **required**,
  `--description`.
- **Prints:** the system's details, as `system show`.
- **Fails with:** `usage`, `disk`, `rule` (the folder already holds a `.vas` file or isn't empty,
  or the ID or name breaks a rule).

```console
$ vizarchitect system create ~/systems/shop --id shop --name Shop --description "The online shop"
{ "ok": true, "result": { "id": "shop", "name": "Shop", "description": "The online shop", "codeArtifacts": "machine", "codeArtifactsFolder": "/home/me/.local/share/VizArchitect/code-artifacts/shop" } }
```

### `system edit`

Changes the system's ID, name or description. Options left out keep what's there. A new ID
renames the system file straight away (`--id store` turns `shop.vas` into `store.vas`), so name
the new file in later commands that pass `--system`. To start or change a plan, use the `plan`
commands.

- **Takes:** `--id`, `--name`, `--description`, `--session`.
- **Prints:** the system's details, as `system show`.
- **Fails with:** `usage`, `folder`, `disk`, `rule`, `locked`.

```console
$ vizarchitect system edit --description "Sells things online"
{ "ok": true, "result": { "id": "shop", "name": "Shop", "description": "Sells things online", "codeLocation": "/home/me/src/shop", "codeArtifacts": "machine", "codeArtifactsFolder": "/home/me/.local/share/VizArchitect/code-artifacts/shop" } }
```

## Plans

A plan is a set of changes to the system, kept apart from it. A plan's file (`<id>.vap`) lives in
the system's plans folder (`plans/` beside the system file) or anywhere else. The `plan` commands
ignore `VIZARCHITECT_PLAN`. A command about one plan names it as its first argument `<plan>`: its
ID in the plans folder, or its `.vap` file anywhere (with no `--system`, that opens the system the
file names). Giving `--plan` as well fails as `usage`. See [guides/plans.md](guides/plans.md).

### `plan list`

Lists the system's plans: those in its plans folder first, then this machine's recent plan files
for it that are outside the plans folder, newest first.

- **Takes:** nothing.
- **Prints:** `[{ id, title, file?, recent }]`. `file` is the plan's full file path (left out
  before the system's first save); `recent` is `true` for a plan file outside the plans folder.
- **Fails with:** `usage`, `folder`, `disk`.

```console
$ vizarchitect plan list
{ "ok": true, "result": [
  { "id": "add-payments", "title": "Add payments", "file": "/home/me/systems/shop/plans/add-payments.vap", "recent": false },
  { "id": "try-queues", "title": "Try queues", "file": "/home/me/sketches/try-queues.vap", "recent": true } ] }
```

### `plan show <plan>`

Shows a plan's details and the change tree of everything it changes.

- **Takes:** `<plan>`.
- **Prints:** `{ id, title, description?, links, createdAt, updatedAt, file?, recent, changes: [{ item, kind, name, planStatus, what?, planProblem?, level?, children }] }`.
  `changes` is the plan's change tree, which follows the map. `item` is in its group's form
  (`component:orders`, `build-unit:orders/api`, `node:…`, `package:…`, `external-system:…`,
  `package-group:<id>`, `package-in-group:<package name>`, `region:<id>`, `node-in-region:<box>`,
  `link:<source>-><target>`, or `<member> step <key>` for a flow step); `level` is the `map show --scope` that shows it. A
  package put in a group by the plan shows as a `package-in-group:` change under its
  `package-group:` change, and a node put in a region as a `node-in-region:` change under its
  `region:` change.
- **Fails with:** `usage`, `folder`, `disk`, `rule` (no plan with that ID).

```console
$ vizarchitect plan show add-payments
{ "ok": true, "planId": "add-payments", "planFile": "/home/me/systems/shop/plans/add-payments.vap", "result": {
  "id": "add-payments", "title": "Add payments", "links": [], "createdAt": "2026-12-01T09:00:00-05:00", "updatedAt": "2026-12-01T09:05:00-05:00",
  "file": "/home/me/systems/shop/plans/add-payments.vap", "recent": false,
  "changes": [{ "item": "system", "kind": "«system»", "name": "Shop", "planStatus": ["modified"], "children": [
    { "item": "component:payments", "kind": "«component»", "name": "Payments", "planStatus": ["new"], "children": [] } ] }] } }
```

### `plan start <id>`

Starts a plan with this ID and opens it, and saves. Its file goes in the plans folder, or at
`--path`: a folder there gets `<id>.vap` in it, and a `.vap` path is used as it is. The plan's file
names the system by its path from there.

- **Takes:** `<id>` (unique among the plans in the plans folder), `--title` **required**,
  `--description`, `--link` (repeat it for several), `--path <folder or .vap file>`, `--session`.
- **Prints:** the plan's details, as `plan show`.
- **Fails with:** `usage`, `folder`, `disk`, `rule` (the ID is taken, or a file is already at
  that path), `locked`.

```console
$ vizarchitect plan start add-payments --title "Add payments" --link https://tickets.example/PAY-1
{ "ok": true, "planId": "add-payments", "planFile": "/home/me/systems/shop/plans/add-payments.vap", "result": {
  "id": "add-payments", "title": "Add payments", "links": ["https://tickets.example/PAY-1"], "createdAt": "2026-12-01T09:00:00-05:00", "updatedAt": "2026-12-01T09:00:00-05:00",
  "file": "/home/me/systems/shop/plans/add-payments.vap", "recent": false, "changes": [] } }
```

### `plan edit <plan>`

Changes a plan's ID, title, description or links, and saves. Options left out keep what's there.
A plan file named after its old ID is renamed after the new one.

- **Takes:** `<plan>`, `--new-id`, `--title`, `--description` (empty clears it), `--link` (repeat
  it; the links given replace the plan's), `--session`. At least one option is needed.
- **Prints:** the plan's details, as `plan show`.
- **Fails with:** `usage` (no option given), `folder`, `disk`, `rule`, `locked`.

```console
$ vizarchitect plan edit add-payments --new-id take-payments --title "Take payments"
{ "ok": true, "planId": "take-payments", "planFile": "/home/me/systems/shop/plans/take-payments.vap", "result": {
  "id": "take-payments", "title": "Take payments", "links": ["https://tickets.example/PAY-1"], "createdAt": "2026-12-01T09:00:00-05:00", "updatedAt": "2026-12-01T09:10:00-05:00",
  "file": "/home/me/systems/shop/plans/take-payments.vap", "recent": false, "changes": [ ... ] } }
```

### `plan remove <plan>`

Deletes a plan and its file, and saves. It never touches the system or other plans.

- **Takes:** `<plan>`, `--session`.
- **Prints:** `{ id, file? }`, the plan that was deleted.
- **Fails with:** `usage`, `folder`, `disk`, `rule`, `locked`.

```console
$ vizarchitect plan remove take-payments
{ "ok": true, "planId": "take-payments", "result": { "id": "take-payments", "file": "/home/me/systems/shop/plans/take-payments.vap" } }
```

### `plan revert <plan>`

Drops every change in a plan, which empties it, and saves. The plan itself stays.

- **Takes:** `<plan>`, `--session`.
- **Prints:** the plan's details, as `plan show`.
- **Fails with:** `usage`, `folder`, `disk`, `rule` (nothing to revert), `locked`.

```console
$ vizarchitect plan revert add-payments
{ "ok": true, "planId": "add-payments", "planFile": "/home/me/systems/shop/plans/add-payments.vap", "result": {
  "id": "add-payments", "title": "Add payments", "links": [], "createdAt": "2026-12-01T09:00:00-05:00", "updatedAt": "2026-12-01T09:20:00-05:00",
  "file": "/home/me/systems/shop/plans/add-payments.vap", "recent": false, "changes": [] } }
```

### `plan copy <plan> <target>`

Copies a plan's file to `<target>`: a folder, for `<id>.vap` in it, or a `.vap` file. The copy
names the same system, by its path from its new place. Takes no edit lock, so it has no
`--session`.

- **Takes:** `<plan>`, `<target>`, `--overwrite` (write over a plan file that's already at the
  target).
- **Prints:** `{ id, title, file, systemFile }`: the copy's full file path and the full path of
  the system file it names.
- **Fails with:** `usage`, `folder`, `disk`, `rule` (no plan with that ID, or a file is already at
  the target and `--overwrite` wasn't given).

```console
$ vizarchitect plan copy add-payments ~/sketches
{ "ok": true, "result": { "id": "add-payments", "title": "Add payments", "file": "/home/me/sketches/add-payments.vap", "systemFile": "/home/me/systems/shop/shop.vas" } }
```

## Components

A component is a deployable part of the system. It holds build units.

### `component list`

Lists every component.

- **Takes:** nothing.
- **Prints:** `{ components: [{ id, name, description? }] }`
- **Fails with:** `usage`, `folder`, `disk`.

```console
$ vizarchitect component list
{ "ok": true, "result": { "components": [
  { "id": "orders", "name": "Orders", "description": "Takes orders" },
  { "id": "billing", "name": "Billing" } ] } }
```

### `component add <id>`

Adds a component.

- **Takes:** `<id>`, `--name` **required**, `--description`, `--session`.
- **Prints:** `{ component: { id, name, description? } }`
- **Fails with:** `usage`, `folder`, `disk`, `rule` (such as an ID already in use), `locked`.

```console
$ vizarchitect component add billing --name Billing
{ "ok": true, "result": { "component": { "id": "billing", "name": "Billing" } } }
```

### `component edit <id>`

Changes or renames a component. Its build units stay with it. Options left out keep what's there.

- **Takes:** `<id>`, `--new-id`, `--name`, `--description`, `--session`.
- **Prints:** `{ component: { id, name, description? } }`
- **Fails with:** `usage`, `folder`, `disk`, `rule`, `locked`.

```console
$ vizarchitect component edit payments --new-id pay
{ "ok": true, "result": { "component": { "id": "pay", "name": "Payments" } } }
```

### `component remove <id>`

Removes a component and its build units.

- **Takes:** `<id>`, `--session`.
- **Prints:** `{}`
- **Fails with:** `usage`, `folder`, `disk`, `rule` (such as no component with that ID),
  `locked`.

```console
$ vizarchitect component remove pay
{ "ok": true, "result": {} }
```

### `component revert <id>`

Drops the plan's change to a component and every change inside it (its build units and code). **Plan only.**

- **Takes:** the same arguments as its `remove`, `--session`.
- **Prints:** `{}`
- **Fails with:** `usage`, `folder`, `disk`, `rule` (no plan, or nothing to revert), `locked`.

## Build units

A build unit is one unit of code the language builds, such as a C# project, inside a component.

### `build-unit list`

Lists build units, with where their code is, when it was last read, and why it couldn't be.

- **Takes:** `--component <id>` (only that component's build units).
- **Prints:** `{ buildUnits: [{ componentId, id, name, description?, codePath?, languageAdapter?, lastGeneratedAt?, codeProblem? }] }`
- **Fails with:** `usage`, `folder`, `disk`.

```console
$ vizarchitect build-unit list --component orders
{ "ok": true, "result": { "buildUnits": [
  { "componentId": "orders", "id": "api", "name": "Orders API",
    "codePath": "Orders.Api/Orders.Api.csproj", "languageAdapter": "csharp",
    "lastGeneratedAt": "2026-12-01T10:00:59.3852327-05:00" } ] } }
```

### `build-unit add <component> <id>`

Adds a build unit to a component.

- **Takes:** `<component>`, `<id>`, `--name` **required**, `--description`, `--code-path` (a full
  path inside the code location, or one relative to it), `--adapter` (the language adapter that
  reads its code: `csharp` or `typescript`), `--session`.
- **Prints:** `{ buildUnit: { ... } }`, the same fields as `build-unit list`.
- **Fails with:** `usage`, `folder`, `disk`, `rule`, `locked`.

```console
$ vizarchitect build-unit add orders api --name "Orders API"
{ "ok": true, "result": { "buildUnit": { "componentId": "orders", "id": "api", "name": "Orders API" } } }
```

### `build-unit edit <component> <id>`

Changes or renames a build unit, or sets its code path or language adapter. Options left out keep
what's there; an empty `--code-path` or `--adapter` clears it.

- **Takes:** `<component>`, `<id>`, `--new-id`, `--name`, `--description`, `--code-path`,
  `--adapter`, `--session`.
- **Prints:** `{ buildUnit: { ... } }`
- **Fails with:** `usage`, `folder`, `disk`, `rule` (such as a code path outside the code
  location), `locked`.

```console
$ vizarchitect build-unit edit orders api --code-path Orders.Api/Orders.Api.csproj --adapter csharp
{ "ok": true, "result": { "buildUnit": { "componentId": "orders", "id": "api", "name": "Orders API",
  "codePath": "Orders.Api/Orders.Api.csproj", "languageAdapter": "csharp" } } }
```

### `build-unit remove <component> <id>`

Removes a build unit and its links.

- **Takes:** `<component>`, `<id>`, `--session`.
- **Prints:** `{}`
- **Fails with:** `usage`, `folder`, `disk`, `rule`, `locked`.

```console
$ vizarchitect build-unit remove billing core
{ "ok": true, "result": {} }
```

### `build-unit move <component> <id>`

Moves a build unit, with its code and links, to another component. With `--plan`, the move goes
into that plan; without it, it changes the system as it is now. A build unit already in the
component is left as it is.

- **Takes:** `<component>`, `<id>`, `--to <component>` **required**, `--session`.
- **Prints:** `{ buildUnit: { ... }, droppedPlacements: [{ box, name, region }] }`: the build unit in its new
  component, and the nodes that left their own regions because the new component is in one.
- **Fails with:** `usage`, `folder`, `disk`, `rule` (no such build unit or component, or its ID or
  name is taken in the other component), `locked`.

```console
$ vizarchitect build-unit move orders api --to billing --plan add-payments
{ "ok": true, "planId": "add-payments", "result": { "buildUnit": { "componentId": "billing", "id": "api", "name": "Orders API", "planStatus": ["moved"] } } }
```

### `build-unit revert <component> <id>`

Drops the plan's change to a build unit and every change inside it. **Plan only.**

- **Takes:** the same arguments as its `remove`, `--session`.
- **Prints:** `{}`
- **Fails with:** `usage`, `folder`, `disk`, `rule` (no plan, or nothing to revert), `locked`.

## External systems

An external system is one the system talks to but doesn't own, such as an outside service.

### `external-system list`

Lists every external system.

- **Takes:** nothing.
- **Prints:** `{ externalSystems: [{ id, name, description? }] }`
- **Fails with:** `usage`, `folder`, `disk`.

### `external-system add <id>`

Adds an external system.

- **Takes:** `<id>`, `--name` **required**, `--description`, `--session`.
- **Prints:** `{ externalSystem: { id, name, description? } }`
- **Fails with:** `usage`, `folder`, `disk`, `rule`, `locked`.

```console
$ vizarchitect external-system add stripe --name Stripe
{ "ok": true, "result": { "externalSystem": { "id": "stripe", "name": "Stripe" } } }
```

### `external-system edit <id>`

Changes or renames an external system. Its links follow a new ID.

- **Takes:** `<id>`, `--new-id`, `--name`, `--description`, `--session`.
- **Prints:** `{ externalSystem: { id, name, description? } }`
- **Fails with:** `usage`, `folder`, `disk`, `rule`, `locked`.

```console
$ vizarchitect external-system edit stripe --description "Card payments"
{ "ok": true, "result": { "externalSystem": { "id": "stripe", "name": "Stripe", "description": "Card payments" } } }
```

### `external-system remove <id>`

Removes an external system and its links.

- **Takes:** `<id>`, `--session`.
- **Prints:** `{}`
- **Fails with:** `usage`, `folder`, `disk`, `rule`, `locked`.

### `external-system revert <id>`

Drops the plan's change to an external system. **Plan only.**

- **Takes:** the same arguments as its `remove`, `--session`.
- **Prints:** `{}`
- **Fails with:** `usage`, `folder`, `disk`, `rule` (no plan, or nothing to revert), `locked`.

## Links

A link joins two items through an integration pattern, from a source point on one to a target
point on the other. You can make links between two build units in one component, between two
systems (the open system and an external system), or between two regions. Links between code are found in code.

### `link list`

Lists the saved links.

- **Takes:** `--scope <scope>` (only links with an end in this scope).
- **Prints:** `{ links: [{ source, sourcePoint, target, targetPoint, pattern, patternId, isFromCode }] }`
- **Fails with:** `usage`, `folder`, `disk`.

```console
$ vizarchitect link list --scope component:orders
{ "ok": true, "result": { "links": [ { "source": "build-unit:orders/api", "sourcePoint": "source-reference",
  "target": "build-unit:orders/domain", "targetPoint": "source-code", "pattern": "package reference",
  "patternId": "package-reference", "isFromCode": false } ] } }
```

### `link targets <source>`

Lists what a link from a source point could end at, through which target points and patterns, or
why not. Run it before `link add` to find a valid target point and pattern.

- **Takes:** `<source>` (`system`, `external-system:<id>`, `region:<id>` or `build-unit:<component>/<id>`),
  `--point` **required** (the source point's ID, from `patterns list`).
- **Prints:** `{ targets: [{ item, pairs: [{ targetPoint, pattern }], refusedReason? }] }`
- **Fails with:** `usage`, `folder`, `disk`.

```console
$ vizarchitect link targets system --point system-dependency
{ "ok": true, "result": { "targets": [ { "item": "external-system:stripe",
  "pairs": [ { "targetPoint": "system-dependency-target", "pattern": "calls-out-to" } ] } ] } }
```

### `link add <source> <target>`

Adds a link. In a plan, the ends can also be types or members, written
`node:<build-unit or package>#<code key>`. That's how a plan says a planned class implements an
interface or inherits a base class, so method flows show it as one of the interface's
implementations.

- **Takes:** `<source>`, `<target>`, `--source-point` **required**, `--target-point`
  **required**, `--pattern` **required** (the pattern's ID), `--session`.
- **Prints:** `{ link: { ... } }`, the same fields as `link list`.
- **Fails with:** `usage`, `folder`, `disk`, `rule` (such as a pattern that doesn't pair those
  points, or a link that would make a loop), `locked`.

```console
$ vizarchitect link add system external-system:stripe --source-point system-dependency --target-point system-dependency-target --pattern calls-out-to
{ "ok": true, "result": { "link": { "source": "system", "sourcePoint": "system-dependency",
  "target": "external-system:stripe", "targetPoint": "system-dependency-target",
  "pattern": "calls out to", "patternId": "calls-out-to", "isFromCode": false } } }
```

```console
$ vizarchitect link add 'node:build-unit:orders/api#T:Shop.EmailNotifier' 'node:build-unit:orders/api#T:Shop.INotifier' --source-point type --target-point interface --pattern implements --plan add-payments
```

Two regions are joined by "depends on" (`--source-point dependent-region --target-point needed-region
--pattern depends-on`), which refuses a loop, or "results in calls to" (find its points with
`patterns list` and `link targets`). A region can't be connected to one it's inside.

```console
$ vizarchitect link add region:ui region:ports --source-point dependent-region --target-point needed-region --pattern depends-on
```

### `link remove <source> <target>`

Removes a link made by hand. Links found in code can't be removed.

- **Takes:** the same as `link add`.
- **Prints:** `{}`
- **Fails with:** `usage`, `folder`, `disk`, `rule`, `locked`.

### `link revert <source> <target>`

Drops the plan's change to a link. **Plan only.** It takes `--source-point`, `--target-point` and `--pattern`, as `link remove` does. A link end can be a code node (`node:…`) under a plan.

- **Takes:** the same arguments as its `remove`, and the same options, `--session`.
- **Prints:** `{}`
- **Fails with:** `usage`, `folder`, `disk`, `rule` (no plan, or nothing to revert), `locked`.

### `patterns list`

Lists the integration patterns, and the source points on each kind of item.

- **Takes:** nothing.
- **Prints:** `{ patterns: [{ id, name }], points: [{ itemKind, sourcePoints: [{ id, name }] }] }`
- **Fails with:** `usage`, `folder`, `disk`.

```console
$ vizarchitect patterns list
{ "ok": true, "result": {
  "patterns": [ { "id": "package-reference", "name": "package reference" }, { "id": "calls-out-to", "name": "calls out to" }, ... ],
  "points": [ { "itemKind": "buildUnit", "sourcePoints": [ { "id": "package-manager", "name": "package manager" },
                                                           { "id": "source-reference", "name": "source reference" } ] },
              { "itemKind": "system", "sourcePoints": [ { "id": "system-dependency", "name": "system dependency" } ] }, ... ] } }
```

## Code

### `code generate <build-units>...`

Reads (generates or refreshes) the build units' code through their language adapters, plus any
build unit their code uses that was never read.

- **Takes:** one or more `build-unit:<component>/<id>`, `--session`, `--parallel <n>` (read up to
  n build units at once for this run; 1 or more; without it, this machine's setting, 5 unless
  changed).
- **Prints:** `{ buildUnits: [...] }`, the build units named. A build unit whose code couldn't be
  read has a `codeProblem`; that's not a failure.
- **Logs:** while it reads, one progress line per stage of each build unit and per member to
  standard error, such as `[3/13] MiRead.Core · Reading method flows · 120/996 Service.Place`.
  `[3/13]` is how many of the run's build units are done out of its total. Several build units
  are read at once, so their lines mix. Standard output still holds only the answer.
- **Fails with:** `usage` (also `--parallel` under 1), `folder`, `disk`, `rule`, `locked`.

```console
$ vizarchitect code generate build-unit:orders/api
{ "ok": true, "result": { "buildUnits": [ { "componentId": "orders", "id": "api", "name": "Orders API",
  "codePath": "Orders.Api/Orders.Api.csproj", "languageAdapter": "csharp",
  "lastGeneratedAt": "2026-12-01T10:00:59.3852327-05:00" } ] } }
```

### `code refresh-all`

Reads every build unit that has a language adapter and a code path.

- **Takes:** `--session`, `--parallel <n>`, as `code generate` does.
- **Prints:** `{ buildUnits: [...] }`, every build unit.
- **Logs:** progress lines to standard error, as `code generate` does.
- **Fails with:** `usage` (also `--parallel` under 1), `folder`, `disk`, `rule`, `locked`.

### `code kinds <owner>`

Lists the kinds of code item a build unit or package can plan, from its language adapter, with the
details each kind takes. `<owner>` is `build-unit:<component>/<id>` or `package:<key>`.

- **Takes:** `<owner>`.
- **Prints:** `{ kinds: [{ kind, labels, details: [{ name, label, isList }] }] }`
- **Fails with:** `usage`, `folder`, `rule`.

### `code add <owner> <name>`

Plans a new code item in a build unit or package. **Plan only.**

- **Takes:** `<owner>`, `<name>`, `--kind <label>` **required** (one of `code kinds`'s labels,
  with or without `«»`), `--parent <node>` (none: the top of its owner), `--description`,
  `--detail <name=value>` (repeat it; a list detail repeats the name), `--session`.
- **Prints:** `{ box }`, the new item as `map show` shows it.
- **Fails with:** `usage` (such as a `--detail` without `=`), `folder`, `disk`, `rule`, `locked`.

```console
$ vizarchitect code add build-unit:orders/api Invoice --kind class --parent node:build-unit:orders/api#N:Shop.Orders --plan add-payments
{ "ok": true, "planId": "add-payments", "result": { "box": { "key": "node:build-unit:orders/api#T:Shop.Orders.Invoice", "kind": "«class»", "name": "Invoice", "planStatus": ["new"] } } }
```

### `code edit <node>`

Changes a planned or existing code item's name, kind, description or details. Options left out
keep what's there. **Plan only.**

- **Takes:** `<node>`, `--name`, `--kind`, `--description`, `--detail <name=value>`, `--session`.
- **Prints:** `{ box }`
- **Fails with:** `usage`, `folder`, `disk`, `rule`, `locked`.

### `code move <node>`

Moves a code item, with everything inside it, under another parent: in its own build unit or
package, or in another one. Code that used it, and the "package reference" links between build
units, follow it. **Plan only.**

- **Takes:** `<node>`; `--parent <ref>`: a code item (`node:<build-unit or package>#<code key>`)
  in any build unit or package, or a build unit (`build-unit:<component>/<id>`) or package
  (`package:<name>@<version>`) for its top (none: the top of the item's own build unit or
  package); `--remove-unused-links` to also remove the saved package references no code uses
  after the move; `--session`.
- **Prints:** `{ box, addedLinks: [link], unusedLinks: [link], removedUnusedLinks, droppedPlacements }`: the
  item's box in its new place, the package references the move added, the saved ones it leaves unused,
  whether those were removed, and the nodes that left their own regions because the new place is in one.
- **Fails with:** `usage` (a bad reference, or a component as the parent), `folder`, `disk`,
  `rule` (no plan open; a kind that can't go there; into itself; one of the same kind and name is
  already there; or "This would make a loop: A → B → A."), `locked`.

### `code remove <node>`

Plans removing a code item. **Plan only.**

- **Takes:** `<node>`, `--session`.
- **Prints:** `{}`
- **Fails with:** `usage`, `folder`, `disk`, `rule`, `locked`.

### `code revert <node>`

Drops the plan's change to a code item and every change inside it. **Plan only.**

- **Takes:** the same arguments as its `remove`, `--session`.
- **Prints:** `{}`
- **Fails with:** `usage`, `folder`, `disk`, `rule` (no plan, or nothing to revert), `locked`.

## Packages

An external package is a library the code uses, keyed `<name>@<version>`. A plan can add, change
and remove packages; code items go in them with `code add package:<key> …`.

### `package add <name>`

Plans a new external package. **Plan only.**

- **Takes:** `<name>`, `--version` **required**, `--session`.
- **Prints:** `{ package: { key, name, version, group? } }`; `group` is the ID of the package
  group it's in, left out when it's in none.
- **Fails with:** `usage`, `folder`, `disk`, `rule`, `locked`.

```console
$ vizarchitect package add Stripe.net --version 45.0.0 --plan add-payments
{ "ok": true, "planId": "add-payments", "result": { "package": { "key": "Stripe.net@45.0.0", "name": "Stripe.net", "version": "45.0.0", "planStatus": ["new"] } } }
```

### `package edit <key>`

Changes a package's name or version. **Plan only.**

- **Takes:** `<key>`, `--name`, `--version`, `--session`.
- **Prints:** `{ package }`
- **Fails with:** `usage`, `folder`, `disk`, `rule`, `locked`.

### `package remove <key>`

Plans removing a package. **Plan only.**

- **Takes:** `<key>`, `--session`.
- **Prints:** `{}`
- **Fails with:** `usage`, `folder`, `disk`, `rule`, `locked`.

### `package revert <key>`

Drops the plan's change to a package and every change inside it. **Plan only.**

- **Takes:** the same arguments as its `remove`, `--session`.
- **Prints:** `{}`
- **Fails with:** `usage`, `folder`, `disk`, `rule` (no plan, or nothing to revert), `locked`.

## Package groups

A package group is a named group of external packages, drawn as one box on the map. Each package
is in one group at most. Packages are named by their name, not their key; capitals don't matter.
Group IDs must be unique, and so must group names (ignoring capitals). Under a plan, these changes
go into the plan like any other.

### `package-group list`

Lists every package group and the packages in it.

- **Takes:** nothing.
- **Prints:** `{ packageGroups: [{ id, name, description?, packages }] }`, in the order the groups
  were made.
- **Fails with:** `usage`, `folder`, `disk`.

### `package-group show <id>`

Shows one package group and the packages in it.

- **Takes:** `<id>`.
- **Prints:** `{ packageGroup: { id, name, description?, packages } }`
- **Fails with:** `usage`, `folder`, `disk`, `rule` (no group with that ID).

### `package-group add <id>`

Makes a package group and puts packages in it. A package that was in another group leaves that
group; the old group stays, even if it's left empty. A group must start with at least one package.

- **Takes:** `<id>`, `--name` **required**, `--description`, `--package <name>` **required**
  (repeat it for several), `--session`.
- **Prints:** `{ packageGroup: { id, name, description?, packages } }`
- **Fails with:** `usage` (such as no `--package`), `folder`, `disk`, `rule` (such as an ID or name
  already in use, or no package with that name), `locked`.

```console
$ vizarchitect package-group add payments --name Payments --package Stripe.net --plan add-payments
{ "ok": true, "planId": "add-payments", "result": { "packageGroup": { "id": "payments", "name": "Payments", "packages": ["Stripe.net"], "planStatus": ["new"] } } }
```

### `package-group edit <id>`

Changes or renames a package group. Its packages stay with it. Options left out keep what's there;
an empty `--description` clears it.

- **Takes:** `<id>`, `--new-id`, `--name`, `--description`, `--session`.
- **Prints:** `{ packageGroup: { id, name, description?, packages } }`
- **Fails with:** `usage`, `folder`, `disk`, `rule`, `locked`.

```console
$ vizarchitect package-group edit payments --description "Card payments"
{ "ok": true, "result": { "packageGroup": { "id": "payments", "name": "Payments", "description": "Card payments", "packages": ["Stripe.net"] } } }
```

### `package-group remove <id>`

Ungroups a package group. Its packages stay; they're just in no group now.

- **Takes:** `<id>`, `--session`.
- **Prints:** `{}`
- **Fails with:** `usage`, `folder`, `disk`, `rule` (no group with that ID), `locked`.

### `package-group join <id> <names>...`

Moves packages, by name, into a package group. Each one leaves the group it was in; that group
stays, even if it's left empty.

- **Takes:** `<id>`, one or more package names, `--session`.
- **Prints:** `{ packageGroup: { id, name, description?, packages }, droppedPlacements: [{ box, name, region }] }`:
  the group they joined, and the packages that left their own regions because the group is in one.
- **Fails with:** `usage`, `folder`, `disk`, `rule` (no group with that ID, or no package with
  one of the names), `locked`.

```console
$ vizarchitect package-group join payments Polly
{ "ok": true, "result": { "packageGroup": { "id": "payments", "name": "Payments", "packages": ["Stripe.net", "Polly"] } } }
```

### `package-group leave <names>...`

Takes packages, by name, out of the groups they're in. The groups stay, even if they're left empty.

- **Takes:** one or more package names, `--session`.
- **Prints:** `{}`
- **Fails with:** `usage`, `folder`, `disk`, `rule` (no package with one of the names), `locked`.

### `package-group revert <id>`

Drops the plan's change to a package group, and the plan's changes that put packages in it. With
`--package <name>`, drops only that package's change of group. **Plan only.**

- **Takes:** `<id>`, `--package <name>`, `--session`.
- **Prints:** `{}`
- **Fails with:** `usage`, `folder`, `disk`, `rule` (no plan, or nothing to revert), `locked`.

```console
$ vizarchitect package-group revert payments --package Polly --plan add-payments
{ "ok": true, "planId": "add-payments", "result": {} }
```

## Regions

A region is a named, colored area of the map, such as a layer of the architecture, that holds nodes and
other regions. Placing a node in one never changes the item it belongs to. A region can be hollow, so it
can surround another in its middle, or be a sub-region: a part of the region around it. Region IDs and
names are unique (names ignoring capitals). Under a plan, these changes go into the plan like any other.
Connect two regions with `link add`. The commands never ask first; what a change dropped along the way is
in the answer.

### `region list`

Lists every region, with what's in it and how it's arranged on each map level.

- **Takes:** nothing.
- **Prints:** `{ regions: [{ ... }] }`. See [answers-and-failures.md](answers-and-failures.md#regions).
- **Fails with:** `usage`, `folder`, `disk`.

### `region show <id>`

Shows one region.

- **Takes:** `<id>`.
- **Prints:** `{ region: { ... } }`
- **Fails with:** `usage`, `folder`, `disk`, `rule` (no region with that ID).

### `region add <id>`

Adds an empty region. The map's layout places it until it's arranged.

- **Takes:** `<id>`, `--name` **required**, `--description`, `--shape rectangle|circle|oval|triangle|hexagon|octagon`
  (default: `rectangle`), `--hollow`, `--color <#RRGGBB>` (default: a pastel no region on the level
  uses), `--parent <id>` (the region to put it in), `--sub-region` (make it a part its parent is
  divided into, after any others; needs `--parent`, and takes no `--shape` or `--hollow`),
  `--middle-of <id>` (the hollow region whose middle it goes in; can't go with `--parent`),
  `--level <scope>` (the map level it's made on; default: `system`), `--session`.
- **Prints:** `{ region: { ... } }`
- **Fails with:** `usage`, `folder`, `disk`, `rule` (such as an ID or name already in use), `locked`.

```console
$ vizarchitect region add domain --name Domain --shape circle
{ "ok": true, "result": { "region": { "id": "domain", "name": "Domain", "shape": "circle", "hollow": false, "color": "#CFE8A9",
  "isSubRegion": false, "regions": [], "nodes": [], "levels": [], "links": [] } } }
$ vizarchitect region add ports --name Ports --shape circle --hollow
```

### `region edit <id>`

Changes a region's details, what it's in, or what's around it. Options left out keep what's there. If
any part is refused, nothing is saved.

- **Takes:** `<id>`, `--new-id`, `--name`, `--description`, `--shape`, `--hollow true|false` (making it
  solid lets go of the region in it), `--color`, `--parent <id>` (empty takes it out; a sub-region
  stops being one), `--sub-region`, `--middle-of <id>` (empty takes it out; can't go with
  `--parent`), `--session`.
- **Prints:** `{ region: { ... }, dropped: { placements, links, surroundings } }`
- **Fails with:** `usage`, `folder`, `disk`, `rule`, `locked`.

```console
$ vizarchitect region edit domain --middle-of ports
{ "ok": true, "result": { "region": { "id": "domain", "name": "Domain", "shape": "circle", "hollow": false, "color": "#CFE8A9",
  "isSubRegion": false, "surroundedBy": "ports", "regions": [], "nodes": [], "levels": [], "links": [] },
  "dropped": { "placements": [], "links": [], "surroundings": [] } } }
```

### `region remove <id>`

Removes a region, the regions nested in it, and their connections, without asking. Their nodes stay in
the system, in the region around it if there is one.

- **Takes:** `<id>`, `--session`.
- **Prints:** `{ removedRegions: [id], removedLinks: [link] }`
- **Fails with:** `usage`, `folder`, `disk`, `rule` (no region with that ID), `locked`.

### `region place <id> <boxes>...`

Puts nodes or regions in a region, out of any they were in.

- **Takes:** `<id>`, one or more boxes (`component:<id>`, `external-system:<id>`,
  `build-unit:<component>/<id>`, `package:<name>@<version>`, `region:<id>` or `node:<owner>#<key>`),
  `--session`.
- **Prints:** `{ region: { ... }, dropped: { placements, links, surroundings } }`
- **Fails with:** `usage`, `folder`, `disk`, `rule` (such as a node inside one that's already in a
  region), `locked`.

```console
$ vizarchitect region place domain component:orders
{ "ok": true, "result": { "region": { "id": "domain", "name": "Domain", "shape": "circle", "hollow": false, "color": "#CFE8A9",
  "isSubRegion": false, "surroundedBy": "ports", "regions": [],
  "nodes": [ { "box": "component:orders", "name": "Orders", "isOnThisMachine": true } ], "levels": [], "links": [] },
  "dropped": { "placements": [], "links": [], "surroundings": [] } } }
```

### `region take-out <boxes>...`

Takes nodes or regions out of the regions they're in. A node leaves every region, even when its region
is nested in another.

- **Takes:** one or more boxes, as for `region place`, `--session`.
- **Prints:** `{}`
- **Fails with:** `usage`, `folder`, `disk`, `rule`, `locked`.

### `region arrange <id>`

Moves, sizes or turns a region on one map level. Options left out keep what's there. Giving a region in a
hollow one's middle a position takes it out.

- **Takes:** `<id>`, `--level <scope>` **required**, and at least one of: `--x` with `--y` (its center,
  from the center of its parent region, if any), `--rotation` (degrees, clockwise), `--width` with
  `--height` (before it's turned; the map draws it bigger when its contents don't fit),
  `--middle-width` with `--middle-height` (its hollow middle, and the region in it), `--share` (the
  part of its parent a sub-region takes up, more than 0 and at most 1), `--after <id>` (the
  sub-region it goes after; empty puts it first), or `--reset` alone (clear how it's arranged, so the
  map's layout places it); `--session`.
- **Prints:** `{ region: { ... }, dropped: { placements, links, surroundings } }`
- **Fails with:** `usage` (nothing to change, or options that don't go together), `folder`, `disk`,
  `rule`, `locked`.

```console
$ vizarchitect region arrange ui --level system --x 700 --y 300 --width 400 --height 240
$ vizarchitect region arrange ui --level system --reset
```

### `region share-equally <id>`

Divides a region equally between the sub-regions a map level shows.

- **Takes:** `<id>`, `--level <scope>` **required**, `--session`.
- **Prints:** `{ region: { ... } }`
- **Fails with:** `usage`, `folder`, `disk`, `rule`, `locked`.

### `region revert <id>`

Drops the plan's change to a region, and the plan's changes that put nodes in it. With `--node <box>`,
drops only that node's place in it. **Plan only.**

- **Takes:** `<id>`, `--node <box>`, `--session`.
- **Prints:** `{}`
- **Fails with:** `usage`, `folder`, `disk`, `rule` (no plan, or nothing to revert), `locked`.

## Code locations

### `code-location show`

Shows both code locations, which one is picked, and the one in use.

- **Takes:** nothing.
- **Prints:** `{ inUse?, machine?, shared?, picked? }`
- **Fails with:** `usage`, `folder`, `disk`.

### `code-location set <path>`

Sets the code location: the folder build units' code paths are inside.

- **Takes:** `<path>`, and one of `--machine` (kept on this machine only, for both apps; written
  right away, takes no lock) or `--shared` (shared with the system, saved relative to its folder),
  `--session`.
- **Prints:** `{ inUse?, machine?, shared?, picked? }`
- **Fails with:** `usage`, `folder`, `disk`, `rule`, `locked` (with `--shared` only).

```console
$ vizarchitect code-location set ../shop-code --shared
{ "ok": true, "result": { "inUse": "/home/me/systems/shop-code", "machine": "/home/me/src/shop",
  "shared": "../shop-code", "picked": "shared" } }
```

### `code-location pick <source>`

Picks which code location this machine uses when the system has both: `machine` or `shared`.
Written right away; takes no lock.

- **Takes:** `<source>`.
- **Prints:** `{ inUse?, machine?, shared?, picked? }`
- **Fails with:** `usage`, `folder`, `disk`.

## Looking around

### `map show`

Shows one map level: its boxes and lines, rolled up to the boxes directly inside the scope, as a
freshly opened map level does.

- **Takes:** `--scope <scope>` **required** (`world` shows the systems, and `region:<id>` what's in a region),
  `--open <box>` (show a box open, as expanding it on
  the map does; give it once per box), `--packages` (show external packages),
  `--platform-libraries` (show platform libraries among the packages), `--no-other-build-units`
  (below a build unit, leave out other build units and their links), `--diffs-only` (under a
  plan, show only what the plan changes or flags, the boxes a line the plan changes joins to
  those, one step out, and the boxes holding them; needs `--plan`), `--grouping namespace|folder`
  (how build units' code is grouped; default: the languages' own grouping, namespace for C#).
- **Prints:** `{ scope, path, boxes, lines }`. Boxes with code to open (a build unit whose code
  path is a file, a code file, a type or a member) carry `code`: its `file` and `path`, the `line`
  of a type or member, or the `problem` that stops it opening. With `--diffs-only`, each box
  carries `hasLeftOutNeighbors`: whether a box joined to it by a line was left out. The level's regions
  are boxes too, with the nodes placed in them as `children` and their look as `region`. See
  [answers-and-failures.md](answers-and-failures.md#map-level).
- **Fails with:** `usage`, `folder`, `disk`, `rule` (`--diffs-only` with no plan open).

```console
$ vizarchitect map show --scope component:orders
{ "ok": true, "result": { "scope": "component:orders", "path": [],
  "boxes": [
    { "key": "build-unit:orders/api", "kind": "«build unit»", "name": "Orders API", "ownership": "viewed", "canOpen": true, "isOpen": false, "children": [] },
    { "key": "build-unit:orders/domain", "kind": "«build unit»", "name": "Orders domain", "ownership": "viewed", "canOpen": true, "isOpen": false, "children": [] } ],
  "lines": [
    { "from": "build-unit:orders/api", "to": "build-unit:orders/domain", "pattern": "package reference",
      "count": 1, "isRollUp": false, "breakdown": [], "isMissingReference": false } ] } }
```

### `find <text>`

Finds components, build units, code and regions by part of their name, best match first, as View → Find
does in the desktop app.

- **Takes:** `<text>`, `--scope <scope>` (the level looked from; default `system`),
  `--everywhere` (also look in the rest of the system), `--grouping namespace|folder` (how build
  units' code is grouped, for where each item is placed; default as for `map show`).
- **Prints:** `{ items: [{ name, kind, context, place, level? }] }`
- **Fails with:** `usage`, `folder`, `disk`.

```console
$ vizarchitect find ord
{ "ok": true, "result": { "items": [
  { "name": "Orders", "kind": "«component»", "context": [], "place": "currentLevel" },
  { "name": "Orders API", "kind": "«build unit»", "context": ["Orders"], "place": "insideCurrentLevel", "level": "component:orders" } ] } }
```

## Method flows

A member's method flow is what the member does, as a tree: its decisions, loops, try blocks, exits
and inner functions, and the members it uses. A plan can add, change, move and remove its steps.

`<member>` is the member whose flow it is, written as code boxes are
(`node:build-unit:<component>/<id>#<code key>`). `<step>` is a step's key in that flow, as
`flow show` prints it in `step`, such as `0` or `0.1`. A step kind is one of `member-use`,
`decision`, `loop`, `try-block`, `exit` or `inner-function`.

### `flow show <member>`

Shows a member's method flow as a tree, one level at a time, as the method flow level starts in
the desktop app: the member's own steps, with each member it uses closed (`isCollapsed: true`,
showing only the inner functions passed to it). To walk further, run `flow show` again on a used
member's `uses`; only what's walked into is read.

- **Takes:** `<member>`, `--platform-libraries` (also show members of platform libraries),
  `--diffs-only` (under a plan, show only the steps the plan changes or flags and the steps
  holding them; needs `--plan`), `--grouping namespace|folder` (how the `path` goes through the
  build unit's code; default as for `map show`).
- **Prints:** `{ member, path, root, classBoxes }`. `root` is the node for the member, and every
  node below it has the same shape: `{ path, copyKey, kind, name, text?, uses?, classBox?,
  branches: [{ label?, nodes }], loopsBackTo?, isCollapsed, code?, step?, hasLeftOutNeighbors? }`.
  `hasLeftOutNeighbors` is printed only with `--diffs-only`. See
  [answers-and-failures.md](answers-and-failures.md#method-flow).
- **Fails with:** `usage`, `folder`, `disk`, `rule` (such as a member with no flow, code that
  needs refreshing first, or `--diffs-only` with no plan open).

```console
$ vizarchitect flow show node:build-unit:orders/api#M:Shop.Orders.Order.Place --plan add-payments
{ "ok": true, "planId": "add-payments", "result": { "member": "node:build-unit:orders/api#M:Shop.Orders.Order.Place", "path": [ ... ],
  "root": { "path": "0", "copyKey": "member:place", "kind": "method", "name": "Place()", "isCollapsed": false, "branches": [ { "nodes": [
    { "path": "0.0.0", "copyKey": "step:valid", "kind": "decision", "name": "order.IsValid", "text": "order.IsValid", "step": "0", "isCollapsed": false,
      "branches": [ { "label": "order.IsValid", "nodes": [
        { "path": "0.0.0.0.0", "copyKey": "member:save", "kind": "member-use", "name": "Save()",
          "uses": "node:build-unit:orders/api#M:Shop.Orders.Store.Save", "classBox": "box-0", "step": "0.0",
          "isCollapsed": true, "branches": [], "planStatus": ["new"] } ] } ] } ] } ] },
  "classBoxes": [ { "id": "box-0", "label": "Orders API › Shop.Orders.Store", "type": "node:build-unit:orders/api#T:Shop.Orders.Store" } ] } }
```

### `flow add <member>`

Plans a new step in a member's flow. A member use of a member it didn't use before adds a calls
link too; revert that link with `link revert`. **Plan only.**

- **Takes:** `<member>`, `--kind <kind>` **required**, `--uses <box>` (for a member use, the
  member or type it uses), `--step-text <text>` (a decision's or loop's condition, or an exit's
  keyword such as `return` or `throw`), `--name` (for an inner function, its name),
  `--parent <step>` (the step whose branch it goes in; none: the member's own steps),
  `--branch <n>` (which of the parent's branches, from 0; default 0), `--after <step>` (the step
  it goes right after; none: first in the branch), `--session`. The step text option is
  `--step-text` because `--text` asks for readable output.
- **Prints:** `{}`
- **Fails with:** `usage` (such as an unknown kind), `folder`, `disk`, `rule` (no plan, or no
  such step or place), `locked`.

```console
$ vizarchitect flow add node:build-unit:orders/api#M:Shop.Orders.Order.Place --kind member-use --uses node:build-unit:orders/api#M:Shop.Orders.Store.Save --parent 0 --plan add-payments
{ "ok": true, "planId": "add-payments", "result": {} }
```

### `flow edit <member> <step>`

Changes a step: what it uses, its condition or keyword, or its name. Options left out keep what
the step has; a blank `--step-text` clears it. Its kind stays. **Plan only.**

- **Takes:** `<member>`, `<step>`, `--uses <box>`, `--step-text <text>`, `--name`, `--session`.
- **Prints:** `{}`
- **Fails with:** `usage`, `folder`, `disk`, `rule` (no plan, or no such step), `locked`.

```console
$ vizarchitect flow edit node:build-unit:orders/api#M:Shop.Orders.Order.Place 0 --step-text order.IsPaid --plan add-payments
{ "ok": true, "planId": "add-payments", "result": {} }
```

### `flow move <member> <step>`

Moves a step, with the steps inside it, to another place in the same member's flow. **Plan only.**

- **Takes:** `<member>`, `<step>`, `--parent <step>`, `--branch <n>`, `--after <step>` (as
  `flow add` takes them), `--session`.
- **Prints:** `{}`
- **Fails with:** `usage`, `folder`, `disk`, `rule` (no plan, or no such step or place), `locked`.

### `flow remove <member> <step>`

Plans removing a step, with the steps inside it. **Plan only.**

- **Takes:** `<member>`, `<step>`, `--session`.
- **Prints:** `{}`
- **Fails with:** `usage`, `folder`, `disk`, `rule`, `locked`.

### `flow revert <member> <step>`

Drops the plan's change to a step and to the steps inside it. In `plan show`'s `changes`, a
step's change shows as `<member> step <key>`. **Plan only.**

- **Takes:** the same arguments as its `remove`, `--session`.
- **Prints:** `{}`
- **Fails with:** `usage`, `folder`, `disk`, `rule` (no plan, or nothing to revert), `locked`.

## Comments

Comments are notes people and agents leave on a plan. A comment starts a thread, and others reply
under it. A thread sits on one or more boxes and lines, inside one box, or inside the world view.
Every `comment` command needs a plan (`--plan` or `VIZARCHITECT_PLAN`); with none, it fails as
`rule`.

A note write goes straight to the plan file. It takes no edit lock, so it works while the desktop
app or a session holds the lock, and it has no `--session` (giving one fails as `usage`) and no
save. A note written here is marked as an agent's (`isAgent: true`) and signed with your git
email, or your login name when git has none. You can change or delete only your own notes: those
written from the command line under that same name.

`<thread>` is a thread's ID, as `comment list` prints it (`t-…`). `<note>` is a note's ID, as
`comment show` prints it (`n-…`). A box or line is written the way `comment add` takes it:

- a box as `system`, `component:<id>`, `build-unit:<component>/<id>`, `external-system:<id>`,
  `package:<name>@<version>`, `package-group:<id>`, `region:<id>`, `node:<owner>#<key>` or
  `"<member> step <key>"` (a step in a method flow; quote it, as it has spaces);
- a line as `line:<pattern id>:<from box>-><to box>`, such as
  `line:calls-out-to:build-unit:orders/api->build-unit:payments/api`. The pattern ID is the one
  `patterns list` gives (not the pattern's name that `map show` prints). Quote it in the shell,
  as `>` redirects output.

The note's text (`--message`) is Markdown, and can't be blank.

### `comment list`

Lists the plan's threads, oldest first: where each is, who commented, how many replies it has and
who wrote the last. A thread whose boxes and lines are all gone from the plan is left out. It
prints no note text; read a thread with `comment show`.

- **Takes:** `--on <box or line>` (only threads on it), `--waiting` (only threads waiting for an
  agent: their last note wasn't written by an agent).
- **Prints:** `{ threads: [{ id, on: [target], inside?, insideWorld?, author: { name, isAgent }, replyCount, lastReplyBy? }] }`.
  `on` lists the boxes and lines the thread is on that are still in the plan; it's empty for a
  thread inside a box or the world view. `inside` is the box a thread is inside, and
  `insideWorld` is `true` for a thread inside the world view.
- **Fails with:** `usage`, `folder`, `disk`, `rule` (no plan, or the `--on` box or line isn't in
  the plan).

```console
$ vizarchitect comment list --waiting --plan add-payments
{ "ok": true, "planId": "add-payments", "planFile": "/home/me/systems/shop/plans/add-payments.vap", "result": { "threads": [
  { "id": "t-3f9c2a41", "on": ["component:payments"], "author": { "name": "kim@example.com", "isAgent": false }, "replyCount": 0 } ] } }
```

### `comment show <thread>`

Shows one thread: where it is, and every note in it, comment first.

- **Takes:** `<thread>`.
- **Prints:** `{ thread: { id, on: [target], inside?, insideWorld?, notes: [{ id, author: { name, isAgent }, writtenAt, editedAt?, text }] } }`.
  `editedAt` is left out on a note that was never edited. `text` is the note's Markdown.
- **Fails with:** `usage`, `folder`, `disk`, `rule` (no plan, or no such thread).

```console
$ vizarchitect comment show t-3f9c2a41 --plan add-payments
{ "ok": true, "planId": "add-payments", "planFile": "/home/me/systems/shop/plans/add-payments.vap", "result": { "thread": {
  "id": "t-3f9c2a41", "on": ["component:payments"], "notes": [
    { "id": "n-8b10d7e2", "author": { "name": "kim@example.com", "isAgent": false }, "writtenAt": "2026-12-01T09:30:00-05:00",
      "text": "Should this be its own component, or part of **Orders**?" } ] } } }
```

### `comment add <targets>...`

Starts a thread with a comment on one or more boxes and lines. With `--inside`, the thread goes
inside the one box given instead, or inside the world view when no box is given.

- **Takes:** `<targets>...` (the boxes and lines the comment is on; none with `--inside` for the
  world view), `--message <markdown>` **required**, `--inside`.
- **Prints:** `{}`
- **Fails with:** `usage` (no box or line without `--inside`, more than one with `--inside`, a
  line with `--inside`, or a box or line that can't be read), `folder`, `disk`, `rule` (no plan, a
  blank message, or a box or line that isn't in the plan).

```console
$ vizarchitect comment add component:payments component:orders --message "These two share a database. Is that on purpose?" --plan add-payments
{ "ok": true, "planId": "add-payments", "planFile": "/home/me/systems/shop/plans/add-payments.vap", "result": {} }
```

### `comment reply <thread>`

Adds a reply at the end of a thread.

- **Takes:** `<thread>`, `--message <markdown>` **required**.
- **Prints:** `{}`
- **Fails with:** `usage`, `folder`, `disk`, `rule` (no plan, a blank message, or no such
  thread).

```console
$ vizarchitect comment reply t-3f9c2a41 --message "Its own component: it talks to Stripe, and Orders shouldn't." --plan add-payments
{ "ok": true, "planId": "add-payments", "planFile": "/home/me/systems/shop/plans/add-payments.vap", "result": {} }
```

### `comment edit <thread> <note>`

Changes the text of one of your own notes and marks it edited (`editedAt`).

- **Takes:** `<thread>`, `<note>`, `--message <markdown>` **required**.
- **Prints:** `{}`
- **Fails with:** `usage`, `folder`, `disk`, `rule` (no plan, a blank message, no such thread or
  note, or the note isn't yours).

```console
$ vizarchitect comment edit t-3f9c2a41 n-c41e09aa --message "Its own component: it's the only part that talks to Stripe." --plan add-payments
{ "ok": true, "planId": "add-payments", "planFile": "/home/me/systems/shop/plans/add-payments.vap", "result": {} }
```

### `comment remove <thread> <note>`

Deletes one of your own notes. Deleting a thread's comment (its first note) deletes the whole
thread, replies and all.

- **Takes:** `<thread>`, `<note>`.
- **Prints:** `{}`
- **Fails with:** `usage`, `folder`, `disk`, `rule` (no plan, no such thread or note, or the note
  isn't yours).

```console
$ vizarchitect comment remove t-3f9c2a41 n-c41e09aa --plan add-payments
{ "ok": true, "planId": "add-payments", "planFile": "/home/me/systems/shop/plans/add-payments.vap", "result": {} }
```

## Sessions

### `lock`

Starts a session: takes the system's edit lock so only this agent can change it, and prints the
session's token. The session lapses after 10 minutes with no command.

- **Takes:** nothing.
- **Prints:** `{ session, since }`
- **Fails with:** `usage`, `folder`, `disk`, `locked` (another app already holds the lock).

```console
$ vizarchitect lock
{ "ok": true, "result": { "session": "4535b425d0b44d0bb96f5c3d5cd3c368", "since": "2026-12-01T10:00:37.3486599-05:00" } }
```

### `unlock`

Ends a session, letting go of the edit lock.

- **Takes:** `--session` (or `VIZARCHITECT_SESSION`; one of them is needed).
- **Prints:** `{}`
- **Fails with:** `usage` (no session given), `folder`, `disk`.

```console
$ vizarchitect unlock --session 4535b425d0b44d0bb96f5c3d5cd3c368
{ "ok": true, "result": {} }
```
