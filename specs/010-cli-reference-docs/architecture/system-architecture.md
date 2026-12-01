# System Architecture: reference docs for the command-line app

```mermaid
flowchart TB
  Agent([AI agent]) -->|runs commands, reads JSON| Cli
  Agent -->|"man vizarchitect"| Man[man]
  Agent -->|reads| Beside
  Dev([Developer]) -->|edits by hand| DocsSrc

  subgraph Apps["Front ends"]
    Cli["VizArchitect.App.Cli [CHANGED]\nman / man --install / man --json [NEW],\ndescribe: field meanings, failures, docs [CHANGED]"]
  end

  subgraph Repo["Project docs"]
    DocsSrc[("docs/cli/ [NEW]\nvizarchitect.1 (roff), README.md, commands.md,\nanswers-and-failures.md, guides/")]
  end

  subgraph Machine["The machine the app runs on"]
    Beside[("docs/ beside the app [NEW]\ncopy of docs/cli/ made on build")]
    UserMan[("~/.local/share/man/man1/vizarchitect.1 [NEW]\nor $XDG_DATA_HOME/man/man1")]
  end

  Api["VizArchitect.Core.Api / Core\n(unchanged)"]

  DocsSrc -->|copied on build| Beside
  Cli -->|"reads the page; describe names the folder"| Beside
  Cli -->|"man --install copies the page"| UserMan
  Man -->|opens| UserMan
  Cli --> Api
```

**Nuances:**
- **One copy of the docs.** They're written by hand in `docs/cli/` (request OQ1, OQ4) and copied
  to a `docs/` folder beside the `vizarchitect` executable on every build. Nothing is generated
  from `describe`. Whoever changes a command updates `docs/cli/` and the command's `CliText` in
  the same change.
- **The set (OQ3):** `README.md` (what each doc is, and where to start), `vizarchitect.1` (the man
  page, D1), `commands.md` (one entry per command), `answers-and-failures.md` (answer shapes, the
  five failure kinds, exit codes), and `guides/` (create a system, look around the map, change the
  system in a session, read code, the edit lock and "locked" failures). Examples are JSON only
  (OQ6).
- **`vizarchitect man`** (D2, amended) prints the roff text of `docs/vizarchitect.1` beside the app,
  and nothing else. `--json` wraps it in the usual answer. A failure (such as a missing page file)
  is always a JSON answer. Near the top of the page, a line points agents to `--json`.
- **`vizarchitect man --install`** copies the page to `$XDG_DATA_HOME/man/man1/` (default
  `~/.local/share/man/man1/`), for the current user only, with no admin rights. It answers with
  where it went and the man folder to add to `MANPATH` if `man vizarchitect` doesn't find it. On
  most Linux systems `man` already looks there when `~/.local/bin` is on `PATH`.
- **`describe`** keeps every field it prints today and adds: per command, `resultFields` (each
  field's meaning) and `failures` (each failure kind it can give, and when); and at the top,
  `docs` (how to open the man page and where the docs folder is). The root `--help` text names
  both.
- No change to Core, the desktop app, the system folder or the domain.

## Decisions

| ID | Question | Write-up | Status |
|---|---|---|---|
| D1 | What is the man page written in? | [man-page-source](decisions/man-page-source/question.md) | Decided: Hand-written roff |
| D2 | What does `vizarchitect man` print? | [man-command-answer](decisions/man-command-answer/question.md) | Decided: The page on its own, amended (`--json` gives the JSON answer; a line near the top of the page says so) |

## Completion checks

- [x] C1 every action in the `mich-request` outcome has a flow chart, except the actions a
  deferred decision affects.
- [x] C2 every domain concept those actions touch is in a class diagram or ER diagram.
- [x] C3 every endpoint in a flow chart is in its service's API contract, and every endpoint in
  an API contract is in a flow chart.
- [x] C4 every `docs/architecture/` change the design implies is in the architecture doc changes.
- [x] C5 the design follows `docs/conventions/` and `docs/architecture/`, except where a decided
  decision chose otherwise.
- [x] C6 no decision is deferred.

**Fixed while checking:**
- C2: the request touches no domain concept beyond naming them in the docs. The edit lock is the
  only one whose rules the docs explain, and its code doesn't change, so no diagram needs it.
  The interface parts the design adds (result fields, failures, the docs pointer) are in the
  class diagram.
- C3: the "endpoints" here are commands. `man` and `describe` are in both the flows and
  [cli/api-contract.md](cli/api-contract.md).
- C4: D2's amendment is an exception to the CLI's "every answer has one shape" convention, so
  [doc-changes.md](doc-changes.md) records it in the CLI conventions. `services.md` gains the
  shipped docs.
- C5: no new project or build tool (D1 kept pandoc out), so `service-architecture.md`'s hard rules
  hold. The docs folder and man page path are passed into `CommandTree`, the same way the working
  folder and environment are, so tests can point them elsewhere.
