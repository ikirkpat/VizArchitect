# Tasks: request 010, reference docs for the command-line app

**Design:** [request.md](request.md), [architecture/system-architecture.md](architecture/system-architecture.md)

**Prerequisite:** the command-line app from request 009 is on the `009-cli-for-agents` branch
(PR #2), not on `main`. Implement this after PR #2 merges, or on a branch made from
`009-cli-for-agents`.

**Test commands**
- Focused: `dotnet test tests/Apps/VizArchitect.App.Cli.Tests --filter "FullyQualifiedName~<TestName>"`
- Full suite: `dotnet test VizArchitect.sln`

> A RED task whose test fails for the reason it states has succeeded. It isn't a failure to stop on.

**Suites** (from each suite's **When to use**): **Unit** covers a command or output mapping in
`VizArchitect.App.Cli` (tested in `VizArchitect.App.Cli.Tests`), so every RED task here is Unit.
**Integration** covers only Core's `Storage`/`Settings` code and language adapters. **Headless
UI** covers only the desktop app. Neither applies here. The `man` tests read and write files in
a temp folder, which the unit suite's "no real disk" rule doesn't foresee for the CLI (see the
report).

**Actions** (from the flows): A1 print or install the man page
([man-page.md](architecture/cli/flows/man-page.md)), A2 look up a command with `describe`
([describe.md](architecture/cli/flows/describe.md)), A3 find and read the docs
([read-docs.md](architecture/cli/flows/read-docs.md)), A4 keep the docs true
([keep-docs-true.md](architecture/cli/flows/keep-docs-true.md)).

All app paths are under `src/Apps/VizArchitect.App.Cli/`. All test paths are under
`tests/Apps/VizArchitect.App.Cli.Tests/`.

## Phase 1: Setup

- [ ] T001 Create `docs/cli/` with a placeholder `docs/cli/README.md` (title "VizArchitect command-line app: reference docs" and a one-line "Start with the man page"), so the folder exists for the copy in T002.
- [ ] T002 In `src/Apps/VizArchitect.App.Cli/VizArchitect.App.Cli.csproj`, add `<None Include="../../../docs/cli/**/*" Link="docs/%(RecursiveDir)%(Filename)%(Extension)" CopyToOutputDirectory="PreserveNewest" />`, so a build copies `docs/cli/` to `docs/` beside `vizarchitect` (and, through the project reference, beside the tests). Build and check that `bin/.../docs/README.md` exists.

## Phase 2: Foundational

- [ ] T003 Give `CommandTree` (`Commands/CommandTree.cs`) a fourth constructor parameter, `string docsFolder` (the `docs` folder beside the app), kept for the commands that need it. `Program.Main` (`Program.cs`) passes `Path.Combine(AppContext.BaseDirectory, "docs")`. `CliRun` (`tests/.../CliRun.cs`) gains an optional `docsFolder` constructor parameter, defaulting to `Path.Combine(AppContext.BaseDirectory, "docs")`, and passes it on. No behavior changes.
- [ ] T004 Run the full suite: every test still passes.

## Phase 3: A1, print or install the man page

**Goal:** `vizarchitect man` prints the roff page; `--json` wraps it in the usual answer;
`--install` copies it to the user's man folder (D1, D2 amended; request 2, OQ7).
**Test on its own:** `ManCommandTests` with a temp docs folder and a temp `XDG_DATA_HOME`; then
`ShippedDocsTests` against the real copy beside the tests.

- [ ] T005 Write the man page `docs/cli/vizarchitect.1` by hand in roff with the `man` macros (D1): `.TH VIZARCHITECT 1`, then NAME, SYNOPSIS, DESCRIPTION (its **first paragraph** says: "Agents: run `vizarchitect man --json` to get this page inside the usual JSON answer." per D2), COMMANDS (every group and its verbs, one line each, plus `describe`, `find`, `lock`, `unlock`, `man`), OPTIONS (`--folder`, `--text`, `--session`, and `man`'s `--install` and `--json`), EXIT STATUS (0 ok, 1 error, 2 usage), ENVIRONMENT (`VIZARCHITECT_SESSION`, `XDG_DATA_HOME`), FILES (`.vizarchitect.lock` in the system folder; the `docs/` folder beside the executable and what's in it; the installed page's path), EXAMPLES (describe; lock, a change with `--session`, unlock; `man --install`), SEE ALSO (`docs/README.md`, `commands.md`, `answers-and-failures.md`, `guides/`). Answers in examples are JSON (OQ6). Check it renders with `man -l docs/cli/vizarchitect.1`.
- [ ] T006 [A1] RED (Unit): `ManCommandTests.Man_PrintsOnlyTheRoffPage` in `tests/.../Commands/ManCommandTests.cs`. It writes a small `vizarchitect.1` into a temp docs folder, runs `man` through `CliRun` with that folder, and asserts exit 0 and that the output is exactly the file's text. Fails today: there's no `man` command (exit 2, `usage`).
- [ ] T007 [A1] RED (Unit): `ManCommandTests.Man_WithJson_PrintsThePageInsideTheAnswer`: `man --json` gives `ok: true` and `result.page` equal to the file's text. Fails today: no `man` command.
- [ ] T008 [A1] RED (Unit): `ManCommandTests.Man_WhenThePageIsMissing_FailsWithADiskErrorAsJson`: with an empty docs folder, `man` exits 1 and prints a JSON answer with `error.kind` `disk`. Fails today: no `man` command.
- [ ] T009 [A1] GREEN: add `ManPage` (`Running/ManPage.cs`; constructor `(string docsFolder, Func<string, string?> environment)`, `Read()` returns `vizarchitect.1`'s text), `AnswerWriter.Page(TextWriter, string)` (`Output/AnswerWriter.cs`; writes the text as is, returns `OkExitCode`), `SystemFolderRunner.RunPage(CommandCall, Func<string>)` (`Running/SystemFolderRunner.cs`; same error handling as `Run`, success through `AnswerWriter.Page`), `ManPageOutput(string Page)` (`Output/ManPageOutput.cs`), `ManCommand` (`Commands/ManCommand.cs`; builds `man` as a `CliCommand` with a `--json` option: without it, `RunPage`; with it, `Run` returning `ManPageOutput`), its texts in `Text/CliText.cs` (command, `--json` option, result `"roff text; with --json, { page }; with --install, { installedTo, manPath }"`), and `Root.Add(new ManCommand(...).Build())` in `CommandTree`. T006–T008 pass.
- [ ] T010 [A1] REFACTOR: tidy `ManCommand` and `RunPage` to match the CLI's command and runner patterns (read values first, then one runner call; open/act/close not needed). Re-run `ManCommandTests` and `DescribeCommandTests`.
- [ ] T011 [A1] RED (Unit): `ManCommandTests.Man_Install_CopiesThePageIntoXdgDataHome`: with `XDG_DATA_HOME` set to a temp folder through `CliRun.SetEnvironment`, `man --install` exits 0, `<temp>/man/man1/vizarchitect.1` has the page's text, and `result.installedTo` is that path and `result.manPath` is `<temp>/man`. Fails today: `man` has no `--install` option (`usage`).
- [ ] T012 [A1] RED (Unit): `ManCommandTests.Man_Install_WithoutXdgDataHome_UsesHomeLocalShareMan`: with only `HOME` set to a temp folder, the page lands in `<home>/.local/share/man/man1/`. Fails today: no `--install`.
- [ ] T013 [A1] RED (Unit): `ManCommandTests.Man_Install_WhenTheManFolderCantBeWritten_FailsWithADiskError`: `XDG_DATA_HOME` points at a file, not a folder; `man --install` exits 1 with `error.kind` `disk`. Fails today: no `--install`.
- [ ] T014 [A1] GREEN: add `ManPage.Install()` (creates `$XDG_DATA_HOME/man/man1`, else `$HOME/.local/share/man/man1`, and copies the page there; returns a `ManPageInstall(InstalledTo, ManPath)` record in `Running/ManPageInstall.cs`), `ManPageInstallOutput(string InstalledTo, string ManPath)` (`Output/ManPageInstallOutput.cs`), and the `--install` option on `ManCommand` (runs through `Run`, answers with `ManPageInstallOutput`), with its text in `CliText`. T011–T013 pass.
- [ ] T015 [A1] REFACTOR: tidy `ManPage` (one place that works out the man folder from the environment). Re-run `ManCommandTests`.
- [ ] T016 [A1] RED (Unit): `ShippedDocsTests.ManPage_TellsAgentsAboutJsonNearTheTop` in `tests/.../ShippedDocsTests.cs`: reads `docs/vizarchitect.1` beside the tests (`AppContext.BaseDirectory`) and asserts that the first `.PP` paragraph after `.SH DESCRIPTION` contains `vizarchitect man --json`. Fails today if T002's copy hasn't been rebuilt with T005's page; if it passes on first run, mark it a **guard test**.
- [ ] T017 [A1] GREEN: rebuild so T005's page is copied by T002's item; fix the page or the copy item until T016 passes.
- [ ] T018 [A1] REFACTOR: none expected; re-run `ShippedDocsTests` and `ManCommandTests`.

## Phase 4: A2, look up a command with describe

**Goal:** `describe` gives each command's result fields with their meanings, the failures it can
give, and where the docs are; `--help` names them (request 1.2, 3.2, OQ5).
**Test on its own:** `DescribeCommandTests` and `CommandTreeTests` through `CliRun`.

- [ ] T019 [A2] RED (Unit): `DescribeCommandTests.Describe_GivesEachCommandsResultFieldsWithTheirMeanings` in `tests/.../Commands/DescribeCommandTests.cs`: every command has a non-empty `resultFields` list (except `unlock`, whose result is `{}`), each with a non-blank `name` and `meaning`; `component add`'s include `component`. Fails today: `describe` prints no `resultFields`.
- [ ] T020 [A2] RED (Unit): `DescribeCommandTests.Describe_ResultFieldsAreFieldsOfTheResultShape`: every `resultFields[].name` appears in that command's `result` string. Fails today: no `resultFields`.
- [ ] T021 [A2] RED (Unit): `DescribeCommandTests.Describe_GivesEachCommandsFailures`: `component add` lists `usage`, `folder`, `disk`, `rule` and `locked`, each with a non-blank `when`; `component list` lists `usage`, `folder` and `disk` but not `locked`; `describe` and `man` list `usage` and `disk`. Fails today: no `failures`.
- [ ] T022 [A2] RED (Unit): `DescribeCommandTests.Describe_SaysWhereTheDocsAre`: `result.docs.manPage` is `man vizarchitect` and `result.docs.folder` is the `CliRun`'s docs folder. Fails today: no `docs`.
- [ ] T023 [A2] GREEN: add `ResultField(string Name, string Meaning)` and `CommandFailure(string Kind, string When)` (`Commands/ResultField.cs`, `Commands/CommandFailure.cs`); give `CliCommand` (`Commands/CliCommand.cs`) `ResultFields` and `Failures` constructor parameters and properties; add `CommandFailures` (`Commands/CommandFailures.cs`: `NoFolder`, `Read`, `Change`, `ThisMachine`, per the class diagram) and `ResultFields` (`Commands/ResultFields.cs`: one list per result shape), with every meaning and "when" text in `Text/CliText.cs`; add `FieldOutput`, `FailureOutput`, `DocsOutput` (`Output/`); add `ResultFields` and `Failures` to `CommandOutput` and `Docs` to `DescribeOutput`; map them in `DescribeCommand` (`Commands/DescribeCommand.cs`; docs folder from `CommandTree`).
- [ ] T024 [A2] GREEN: pass result fields and failures to every `CliCommand` in `DescribeCommand`, `ManCommand`, `SystemCommands`, `ComponentCommands`, `BuildUnitCommands` (`Commands/`). Use the shared lists, adding a command's own extra failure where it has one (for example `system create`'s `folder` for a folder that isn't empty).
- [ ] T025 [A2] GREEN: the same for `ExternalSystemCommands`, `LinkCommands`, `CodeCommands`, `CodeLocationCommands` (`ThisMachine` for `set --machine` and `pick`), `MapCommands`, `FindCommand`, `PatternCommands`, `LockCommands`. T019–T022 pass.
- [ ] T026 [A2] REFACTOR: remove duplicate field lists in `ResultFields` (share where results share a shape) and keep `CliText` grouped by command. Re-run `DescribeCommandTests`.
- [ ] T027 [A2] RED (Unit): `CommandTreeTests.Help_NamesTheManPageAndTheDocsFolder` in `tests/.../CommandTreeTests.cs`: `--help`'s output contains `vizarchitect man` and `docs`. Fails today: the app description doesn't mention them.
- [ ] T028 [A2] GREEN: extend `CliText.AppDescription` with "Read `vizarchitect man` (or `man vizarchitect` after `vizarchitect man --install`) and the docs folder beside the app; `describe` gives its path." T027 passes.
- [ ] T029 [A2] REFACTOR: none expected; re-run `CommandTreeTests` and `DescribeCommandTests`.

## Phase 5: A3, find and read the docs

**Goal:** the rest of the set (OQ3), written by hand for agents with JSON examples (OQ6), shipped
beside the app (OQ1, OQ8).
**Test on its own:** `ShippedDocsTests` against the copy beside the tests; then read each doc.

- [ ] T030 [A3] RED (Unit): `ShippedDocsTests.Docs_IncludeTheReferenceDocsAndGuides`: beside the tests, `docs/` holds `README.md`, `commands.md`, `answers-and-failures.md` and `guides/create-a-system.md`, `look-around-the-map.md`, `change-the-system.md`, `read-code.md`, `edit-lock.md`. Fails today: only `README.md` and `vizarchitect.1` exist.
- [ ] T031 [A3] GREEN: write `docs/cli/answers-and-failures.md`: the answer envelope; every result shape from `describe` with each field's meaning (the same words as `ResultFields`); the five failure kinds, what causes each and what to do next; the exit codes and which failures give which; `--text` mentioned once as output for people (OQ6).
- [ ] T032 [A3] GREEN: write `docs/cli/commands.md`: one entry per command in `describe` order, with what it does, its arguments and options (which are required), its result, its failures, when to use it, and one example with its JSON answer. Get the examples by running the app (`dotnet run --project src/Apps/VizArchitect.App.Cli -- …`) on a sample system in a temp folder.
- [ ] T033 [A3] GREEN: write the guides in `docs/cli/guides/`, each a short walk-through of commands with their real JSON answers: `create-a-system.md`; `look-around-the-map.md` (map show, scopes, `--open`, find, breakdown); `change-the-system.md` (lock, changes with `--session` or `VIZARCHITECT_SESSION`, unlock); `read-code.md` (code location, code paths, generate, refresh-all); `edit-lock.md` (one app at a time; sessions; one-off changes; 10-minute lapse; the desktop's Take Over; what a `locked` failure says and what to do).
- [ ] T034 [A3] GREEN: replace the placeholder `docs/cli/README.md` with the index: what each doc is for, where to start (the man page, then a guide), and that the same folder is beside the executable as `docs/`. T030 passes.
- [ ] T035 [A3] REFACTOR: read the set end to end; make wording match the man page and `describe` (same names for commands, fields and failure kinds); re-run `ShippedDocsTests`.

## Phase 6: A4, keep the docs true

**Goal:** record in the architecture docs that the reference docs are hand-written and change
with the app (OQ4; [doc-changes.md](architecture/doc-changes.md)). No behavior changes.

- [ ] T036 [P] [A4] Update `docs/architecture/components/vizarchitect-app-cli/conventions.md` as `doc-changes.md` says: the two Interface Design bullets, the `man` exception, and the Commands pattern about fields and failures.
- [ ] T037 [P] [A4] Update `docs/architecture/components/vizarchitect-app-cli/components.md`, `component-diagram.md` and `README.md` as `doc-changes.md` says (`ManCommand`, `ManPage`, `RunPage`, `AnswerWriter.Page`, `ResultFields`/`CommandFailures`, the two new stores, `Program`'s docs folder).
- [ ] T038 [P] [A4] Update the VizArchitect.App.Cli row of `docs/architecture/services.md` (Purpose and Deployed) as `doc-changes.md` says.
- [ ] T039 [A4] Run the full suite: nothing changed in behavior.

## Phase 7: Polish

- [ ] T040 Run `dotnet build` and the full suite `dotnet test VizArchitect.sln`.
- [ ] T041 By hand: run `vizarchitect man`, `man --json`, `man --install`, then `man vizarchitect`, and `describe`; check the page opens and the answers match the docs. If `man vizarchitect` doesn't find the page, check that `result.manPath` is right and the man page's FILES section says to add it to `MANPATH`.

## Dependencies

```text
Setup (T001–T002) → Foundational (T003–T004) → A1 (man page) → A2 (describe) → A3 (docs) → A4 → Polish
```

- A2 needs A1: `describe` lists `man`, and its failures test names it.
- A3 needs A1 and A2: `commands.md` and `answers-and-failures.md` copy the real `man` answers and
  `describe`'s field meanings.
- A4 can start after A2, alongside A3.

## Parallel examples

- **A1:** T006, T007, T008 are in one file, so they're written in a row; T011–T013 likewise. T005
  (the page) can be written while T006–T010 are done.
- **A2:** T024 and T025 touch different files but share `CliText.cs`; do them in a row. T027 can be
  written alongside T019–T022.
- **A3:** T031 and T033's guides can be drafted in parallel once T032's example answers exist.
- **A4:** T036, T037, T038 are separate files: all parallel.

## Implementation strategy

1. **Smallest useful increment:** Setup, Foundational and A1. An agent can then run
   `vizarchitect man` and `man --install` and get the whole app in brief.
2. Then A2, so `describe` explains every field and failure and points to the docs.
3. Then A3, the full set, written from real answers.
4. Then A4 and Polish.

## Completion checks

- [x] C1 every action with a flow chart has a phase.
- [x] C2 every class, table, endpoint and chosen decision option in the design has a task.
- [x] C3 every task traces back to the design, a decision or an answered open question.
- [x] C4 every change to behavior is covered test-first: a RED task (or a marked guard test)
  before its GREEN task, and a REFACTOR task after it.
- [x] C5 every change has a RED task in each test suite whose When to use calls for one, and
  every RED task names its suite.

**Fixed while checking:**
- C2: `ManPageInstall` (`ManPage.Install`'s result) was missing; added to T014. `Program`'s docs
  folder (class diagram) was added to T003.
- C4: the root `--help` change (API contract) had no RED task; added T027–T029.
- C4: shipping the docs beside the app is a build change agents depend on, so T016 and T030 test
  it.
