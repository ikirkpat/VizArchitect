# Architecture doc changes

No new service, module or test suite. The new tests go in the existing unit test suite
(`VizArchitect.App.Cli.Tests`).

## `docs/architecture/services.md`

- **VizArchitect.App.Cli row, Purpose:** append "; ships its reference docs (a man page it can
  print or install, a command reference, an answers and failures reference, and how-to guides)
  in a `docs/` folder beside the executable".
- **VizArchitect.App.Cli row, Deployed:** append "; `docs/cli/` is copied to `docs/` beside the
  executable on build".

## `docs/architecture/components/vizarchitect-app-cli/conventions.md`

- **Interface Design**, replace "**The interface describes itself.** `describe` lists every command
  with its arguments, options and the shape of its result, so an agent needs no other docs." with:
  - **The interface describes itself.** `describe` lists every command with its arguments,
    options, the shape of its result, what each result field means and the failures it can give,
    and says where the reference docs are.
  - **Reference docs ship with the app.** They're written by hand in `docs/cli/` (the man page
    `vizarchitect.1` in roff, the rest in Markdown) and copied to `docs/` beside the executable on
    build. A change to a command's interface updates them in the same change.
- **Interface Design, Exceptions:** append "`man` prints the man page's roff text, not a JSON
  answer, unless `--json` is given; its failures are JSON as usual (decision D2 of
  `specs/010-cli-reference-docs`)."
- **Design Patterns → Commands**, replace "**Every result shape is declared next to its command**
  (`CliCommand.Result`, text in `CliText`), so `describe` stays true without a separate list."
  with "**Every result shape, its fields' meanings and the command's failures are declared next
  to the command** (`CliCommand.Result`, `ResultFields`, `Failures`; text in `CliText`; shared
  lists in `ResultFields` and `CommandFailures`), so `describe` stays true without a separate
  list."

## `docs/architecture/components/vizarchitect-app-cli/components.md`

- **Command groups table:** add a row `ManCommand` | `man` (`--install`, `--json`). Change the
  `DescribeCommand` row to "`describe`: walks the tree and lists every `CliCommand`, with its result
  fields and failures, and where the docs are".
- **Shared options:** append "`ResultField` and `CommandFailure` are what a `CliCommand` declares
  about its result's fields and its failures; `ResultFields` and `CommandFailures` hold the lists
  several commands share."
- **Running:** add a `### ManPage` section: "Reads `vizarchitect.1` from the docs folder beside the
  app (passed in by `Program`), and installs it by copying it to `$XDG_DATA_HOME/man/man1`
  (default `~/.local/share/man/man1`). `SystemFolderRunner.RunPage` runs it for `man`: same error
  handling as `Run`, but a success prints the page through `AnswerWriter.Page`."
- **`AnswerWriter`:** append "`Page` prints text as is, for `man` without `--json`."
- **`Program.cs`, `Startup.cs`:** add "`Program` passes the `docs` folder beside the executable
  (`AppContext.BaseDirectory`) to `CommandTree`."

## `docs/architecture/components/vizarchitect-app-cli/component-diagram.md`

- **Static view:** add `ManCommand` to the Commands subgraph (`Tree --> ManCommand`), `ManPage`
  to Running (`ManCommand --> ManPage`, `ManCommand --> Runner`), and two stores:
  `Docs[("docs/ beside the app\nreference docs, vizarchitect.1")]` (`ManPage --> Docs`) and
  `UserMan[("~/.local/share/man/man1")]` (`ManPage -->|"--install"| UserMan`).
- **Caveats:** add "`man` without `--json` is the one command that prints something other than
  a JSON answer on success."

## `docs/architecture/components/vizarchitect-app-cli/README.md`

- **At a Glance table:** `Running/` row adds "and reading or installing the man page (`ManPage`)".
  Add a line under the table: "The app's reference docs are in `docs/cli/`, copied beside the
  executable on build."
