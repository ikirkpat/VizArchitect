# Class diagram: VizArchitect.App.Cli

```mermaid
classDiagram
  direction LR

  class Program {
    Main(args)
    passes AppContext.BaseDirectory/docs [CHANGED]
  }
  class CommandTree {
    CommandTree(sessions, workingFolder, environment, docsFolder) [CHANGED]
    Run(args, output)
  }
  class CliCommand {
    Result
    ResultFields [NEW]
    Failures [NEW]
  }
  class ResultField {
    <<record>> [NEW]
    Name
    Meaning
  }
  class CommandFailure {
    <<record>> [NEW]
    Kind
    When
  }
  class ResultFields {
    <<static>> [NEW]
    Component, BuildUnit, Link, Map, ...
  }
  class CommandFailures {
    <<static>> [NEW]
    NoFolder, Read, Change, ThisMachine
  }
  class DescribeCommand {
    [CHANGED] adds fields, failures, docs
  }
  class ManCommand {
    [NEW]
    Build()
    --install, --json
  }
  class CommandGroups {
    SystemCommands, ComponentCommands, ...
    [CHANGED] pass fields and failures
  }
  class CliOptions {
    Folder, Text, Session
  }

  class SystemFolderRunner {
    Run(call, work)
    RunPage(call, page) [NEW]
  }
  class ManPage {
    [NEW]
    ManPage(docsFolder, environment)
    Read() string
    Install() ManPageInstall
  }

  class AnswerWriter {
    Ok / Fail
    Page(output, text) [NEW]
  }
  class DescribeOutput {
    Commands
    Docs [NEW]
  }
  class CommandOutput {
    Path, Description, Arguments, Options, Result
    ResultFields [NEW]
    Failures [NEW]
  }
  class DocsOutput {
    <<record>> [NEW]
    ManPage
    Folder
  }
  class FieldOutput {
    <<record>> [NEW]
    Name, Meaning
  }
  class FailureOutput {
    <<record>> [NEW]
    Kind, When
  }
  class ManPageOutput {
    <<record>> [NEW]
    Page
  }
  class ManPageInstallOutput {
    <<record>> [NEW]
    InstalledTo, ManPath
  }
  class CliText {
    [CHANGED] AppDescription points to docs;
    man texts; field meanings; failure whens
  }

  Program --> CommandTree
  CommandTree --> DescribeCommand
  CommandTree --> ManCommand
  CommandTree --> CommandGroups
  CommandGroups --> CliCommand
  DescribeCommand --> CliCommand
  ManCommand --> CliCommand
  CliCommand --> ResultField
  CliCommand --> CommandFailure
  CommandGroups --> ResultFields
  CommandGroups --> CommandFailures
  ResultFields --> CliText
  CommandFailures --> CliText
  ManCommand --> CliOptions
  ManCommand --> SystemFolderRunner
  ManCommand --> ManPage
  DescribeCommand --> SystemFolderRunner
  SystemFolderRunner --> AnswerWriter
  DescribeCommand --> DescribeOutput
  DescribeOutput --> CommandOutput
  DescribeOutput --> DocsOutput
  CommandOutput --> FieldOutput
  CommandOutput --> FailureOutput
  ManCommand --> ManPageOutput
  ManCommand --> ManPageInstallOutput
```

**Notes:**
- `CliCommand` takes its result fields and failures in its constructor, next to `Result`, so every
  command declares what `describe` says about it in one place (the CLI convention "every result
  shape is declared next to its command").
- `ResultFields` holds one list per result shape (several commands share `component`, for
  example). `CommandFailures` holds the four usual failure lists:
  | List | Kinds |
  |---|---|
  | `NoFolder` (`describe`, `man`) | `usage`, `disk` |
  | `Read` | `usage`, `folder`, `disk` |
  | `Change` | `usage`, `folder`, `disk`, `rule`, `locked` |
  | `ThisMachine` (`code-location set --machine`, `pick`) | `usage`, `folder`, `disk`, `rule` |
  A command with its own extra failure (for example `system create`'s non-empty folder) adds it
  to its list.
- `ManPage` lives in `Running/`: it does a command's work (reads a file, copies a file). It reads
  `XDG_DATA_HOME` and `HOME` through the environment function `CommandTree` already takes.
  `ManPageInstall` is its small result (installed path, man folder), mapped to
  `ManPageInstallOutput`.
- `RunPage` works like `Run`: it catches the same errors and prints them as JSON failures. On
  success it prints the text through `AnswerWriter.Page` instead of a JSON answer.
- Records follow the Output conventions: `sealed record`, positional, documented with `<param>`.
