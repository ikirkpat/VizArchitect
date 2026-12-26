# Architecture Conventions

## Terminology

Full details: [Domain Logic, Business Logic, Presentation/API Logic, Data Access Logic](https://micollabhub.atlassian.net/wiki/spaces/MiCH/pages/6222053381/Domain+Logic+Business+Logic+Presentation+API+Logic+Data+Access+Logic)

### Domain Logic (and Domain Model)

Logic and models that give the application knowledge of the real world — the "problem space" the application exists in and is solving. Mostly models, plus methods that compute properties on those models. It does not solve business problems itself; it just lets application/business logic understand the real world it's operating in.

Key characteristic: domain logic has no dependencies on other code. A C# assembly containing only domain logic wouldn't depend on any other library. Adding a dependency on something like data access is a red flag that business/application logic has leaked in.

### Application/Business Logic

The logic that determines how the application solves a real-world problem. It uses the domain layer's models and knowledge to carry out workflows, use cases, and operations — user input validation, saving objects via a persistence layer, returning data to the UI/API layer, managing application events.

This layer does state management (e.g. via repositories) but has no idea *how* that state is actually managed, only *that* it is managed and what can be done with it.

Rule of thumb: domain logic defines *what* can be acted upon (entities/concepts available to the app); business logic defines *how* a problem gets solved using those entities/concepts.

**Overlap with Domain Logic**: as systems grow, the line between domain and business logic isn't always sharp — e.g. a method that maintains state between two properties on a domain model could be argued as either (it models real-world behavior a product owner dictates, but it also satisfies a specific business/UAT requirement). There's no formulaic answer; judge these case by case.

### Data Access Logic

Logic concerned with taking data from the application and storing it somewhere — a database, an API, a cache, or another store. Its purpose is to keep the *implementation* of where/how data is stored out of the application; the app just specifies *what* to store.

A common mistake is merging data access with business logic — e.g. business logic calling directly into an ORM/`DbContext`. Instead, wrap the `DbContext` (or equivalent) in a dedicated data-access class, called through an interface so it stays mockable. (This is the Repository pattern referenced in Horizontal Architecture below.)

### Presentation/API/UI Logic

Logic that faces the user or an outside system — the interface the outside world uses to work with the application. It should contain no business logic; it should only orchestrate calls into application/business logic to get work done. Focused on interpreting user input and displaying/returning results.

In an API, this is framework code: Controllers, Views, HTML, etc.

## Interface Design

The interface for the VizArchitect.App.Cli is designed with the following approach:

The app's only interface is its command line, made for an AI agent (or a person) to drive the
product from outside. Each run is one command; it prints one answer to standard output and exits.
A command may also write a log to standard error while it runs (`code generate` and
`code refresh-all` write their progress there); standard output still holds only the one answer.

- **Commands are `<group> <verb>`.** Each item group is a command (`system`, `component`,
  `build-unit`, `external-system`, `link`, `code`, `package`, `package-group`, `code-location`, `map`,
  `patterns`, `comment`, `region`) with verbs under it (`list`, `show`, `add`, `edit`, `remove`, and a few of its own).
  `join` and `leave` are used only by `package-group`, for moving packages in and out of a group
  ([decision D4](../../../../specs/014-external-package-groups/architecture/decisions/cli-membership/question.md)).
  `place`, `take-out`, `arrange` and `share-equally` are used only by `region`. Region connections are made with `link`
  ([decision D5](../../../../specs/033-architectural-shape-regions/architecture/decisions/cli-region-commands/question.md)).
  Nesting, dividing and surrounding are options on `region add` and `region edit`
  ([decision D8](../../../../specs/033-architectural-shape-regions/architecture/decisions/cli-division-commands/question.md)).
  A few stand alone:
  `describe`, `find`, `lock`, `unlock`. The `flow` group (`show`, `add`, `edit`, `move`,
  `remove`, `revert`) takes a member box (`node:<owner>#<code key>`) as its first argument and,
  for a verb on one step (`edit`, `move`, `remove`, `revert`), the step key second; a step's condition or keyword is `--step-text`, since `--text` already asks for
  readable output. In the same way, a note's Markdown text in the `comment` group (`list`, `show`,
  `add`, `reply`, `edit`, `remove`) is `--message`.
- **An item's identity is positional; everything else is an option.** The IDs that pick the item
  are arguments (`build-unit edit <component> <id>`); its fields are options (`--name`,
  `--description`, `--code-path`). An `edit` keeps any field left out; an empty value clears an
  optional one.
- **Every command takes `--system` and `--text`.** `--system` names the system file (`.vas`); left
  out, the command uses the one `.vas` file in the current folder, and fails with `folder` if
  there's none or several. JSON is the default answer. Every command that changes the system also takes `--session`,
  defaulting to the `VIZARCHITECT_SESSION` environment variable.
- **Any command can run under a plan.** `--plan <id|path>` (or `VIZARCHITECT_PLAN`, read like
  `VIZARCHITECT_SESSION`) runs it under that plan, named by the ID of a plan in the plans folder or
  by its `.vap` file; with a `.vap` and no `--system`, the system is the one the plan file names; `--no-plan` ignores the variable. Under a plan,
  changes go into the plan, reads show the system as planned, every answer (success or failure)
  carries `planId` (and `planFile`) at its root, and every item carries `planStatus` (and `planProblem` when
  flagged).
- **Plans are managed in the `plan` group.** `plan list`, `plan show <plan>`, `plan start <id>`
  (`--title`, `--description`, `--link`, `--path`), `plan edit <plan>` (`--new-id`, …),
  `plan remove`, `plan copy <plan> <target>` (no edit lock) and `plan revert` (every change). The
  plan is the first argument, an ID or a `.vap` path, read the way `--plan` is; these commands
  ignore `VIZARCHITECT_PLAN`. Each group with changeable items keeps its own `revert` verb for one
  item's change (decision D4 of
  [request 017](../../../../specs/017-plans-outside-system-folder/architecture/decisions/cli-plan-group/question.md),
  replacing D5 of request 012).
- **Scopes, boxes and link ends are written as text**, the same way going in and coming out:
  `world`, `system`, `component:<id>`, `build-unit:<component>/<id>`, `package:<name>@<version>`,
  `region:<id>`, `node:<owner>#<code key>`, and, for link ends, `external-system:<id>`. A box a command prints can
  be passed straight back to `map show --open` or `--scope`. A flow step a plan changes is written
  `<member> step <key>`, and a node's place in a region `node-in-region:<box>`. A comment on a line names it `line:<pattern-id>:<from>-><to>`, each end a
  box.
- **Every answer has one shape:** `{ "ok": true, "result": <result> }` or
  `{ "ok": false, "error": { "kind", "message", "lock"? } }`, camelCase, nulls left out. A list
  result is wrapped in an object named for what it holds (`{ "components": [...] }`), a single item
  in one named for the item (`{ "component": {...} }`), and a command with nothing to report gives
  `{}`.
- **The app never asks before a change.** It reads what will be dropped and reports it with the result.
- **Failures are kinds, not exit codes.** `error.kind` is `usage`, `rule`, `folder`, `locked` or
  `disk`; the exit code is only 0 (ok), 1 (error) or 2 (usage). `locked` carries the holder of the
  edit lock.
- **The interface describes itself.** `describe` lists every command with its arguments,
  options, the shape of its result, what each result field means and the failures it can give,
  and says where the reference docs are.
- **Reference docs ship with the app.** They're written by hand in `docs/cli/` (the man page
  `vizarchitect.1` in roff, the rest in Markdown) and copied to `docs/` beside the executable on
  build. A change to a command's interface updates them in the same change.

Exceptions: `system create` takes the new folder as an argument instead of `--system`, and names the system
file after the system's ID;
`code-location set --machine` and `code-location pick` change only this machine's settings, so
they don't save the system and take no edit lock. `comment` writes save straight away and take no
edit lock or `--session`, so they never fail as `locked`; every `comment` command needs a plan. `man` prints the man page's roff text, not a
JSON answer, unless `--json` is given; its failures are JSON as usual (decision D2 of
`specs/010-cli-reference-docs`).

## Organization

The VizArchitect.App.Cli architecture is organized with the following approach:

### 1. Horizontal layers (technical-kind folders)

#### Layers:
1. **Startup** (`Program.cs`, `Startup.cs`) — builds the DI container for Core and the language
   adapters, and runs the command tree. The only place the app uses Core,
   `VizArchitect.CodePort.Net` and `VizArchitect.CodePort.TypeScript` directly
   (`AddCSharpCodeAdapter` and `AddTypeScriptCodeAdapter`, before `AddVizArchitectCore`). Depends on every other layer.
2. **Commands** (`Commands/`) — the command tree: what each command takes, read from the parse
   result, and which work it hands to the runner. Holds no product logic. Depends on Running,
   Output and Text.
3. **Running** (`Running/`) — runs a command's work against a system folder through Core.Api and
   turns Core's errors into answers; reads the command line's own text forms. Depends on Output
   and Core.Api.
4. **Output** (`Output/`) — the records the app prints, the DTO → record mapping, and the writer.
   Depends on Core.Api (for the DTOs it maps) and Running (for `ScopeText`).
5. **Text** (`Text/`) — `CliText`, the app's own words. Depends on nothing.
6. **Core.Api** (`VizArchitect.Core.Api`, a separate module) — what the app calls; implemented by
   `VizArchitect.Core`.

#### Thematic Rules:

- Product rules live in Core, behind Core.Api; the app parses, calls and prints. A command never
  checks a domain rule itself.
- Files are grouped by technical kind, not by feature: a new command group adds a class to
  `Commands/`, its records to `Output/`, its mapping to `OutputMapper`, and its text to `CliText`.
- Every command reaches a system folder through `SystemFolderRunner`, except creating a system and
  starting or ending a session, which have no open system.
- Nothing is kept between runs: each run opens the system it needs and closes it.

## Design Patterns

### Commands

- **One builder class per item group.** A `<Group>Commands` class takes `CliOptions` and the
  runner, and its `Build()` returns the group's `Command` with one `CliCommand` per verb, each
  built by a private `Build<Verb>()` method that declares its arguments and options as locals,
  adds them, and sets the action.
- **Read everything first, then hand off.** An action reads all its values from the parse result
  into locals (and a `CommandCall` from `CliOptions.CallFrom`), then calls one runner method with
  two lambdas: the change (or read), and the answer built from the open system afterwards. Text
  that needs parsing (IDs, scopes) is parsed inside the lambdas, so a bad value becomes an
  answer, not a crash.
- **Every result shape, its fields' meanings and the command's failures are declared next to
  the command** (`CliCommand.Result`, `ResultFields`, `Failures`; text in `CliText`; shared
  lists in `ResultFields` and `CommandFailures`), so `describe` stays true without a separate
  list. A read Core can refuse with a rule error (such as `flow show` for a member with no flow)
  uses `CommandFailures.ReadRefusable`. Command and option names used by more than one group are
  constants in `CommandNames` and `OptionNames`.

### Running

- **Exceptions become error kinds in one place.** `SystemFolderRunner.Run` catches the errors
  Core.Api documents (and `FormatException` for text the app couldn't read) and prints them;
  anything else is left to crash. `EditLockedException` is caught before `DomainRuleException`,
  which it derives from.
- **Open, act, close.** Each runner method opens the system, does one thing, and closes it in a
  `finally`.
- **The plan opens with the system.** `SystemFolderRunner` opens the plan named by the call right
  after opening the system, and hands its ID to `AnswerWriter` for every answer.

### Output

- **Logs go through `CommandCall.Log`** (standard error, also System.CommandLine's `Error`).
  `ProgressLog` writes one line per report to it straight away, under a lock, so lines stay in
  order; its words come from `CliText`.
- **Output records, never DTOs.** What's printed is a `sealed record` in `Output/` with positional
  parameters documented by `<param>` tags, built by a static `OutputMapper` method from a DTO.
  IDs are plain strings and enums are their camelCase names. `OkAnswer` and `FailAnswer` carry an
  optional `planId`; text answers start with `plan: <id>` under a plan.
