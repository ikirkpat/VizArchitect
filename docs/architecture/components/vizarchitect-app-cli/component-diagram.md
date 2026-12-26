# Component Diagram

Two views: the static component/dependency diagram first, then one concrete request traced
through every layer it touches. See [Components](components.md) for detail behind each box.

## Static View — Components & Dependencies

```mermaid
flowchart TB
    subgraph START["Startup (Program.cs, Startup.cs)"]
        Program["Program\nMain: builds services, runs the tree"]
        Startup["Startup\nAddVizArchitectCore (FrontEnd.CommandLine,\nNoteAuthorFinder), AddCSharpCodeAdapter"]
    end

    subgraph CMD["Commands (Commands/)"]
        Tree["CommandTree\nroot command, parse errors → usage"]
        Groups["Command groups\nSystemCommands, ComponentCommands, BuildUnitCommands,\nExternalSystemCommands, LinkCommands, CodeCommands,\nCodeLocationCommands, MapCommands, FindCommand,\nPatternCommands, LockCommands, PackageCommands,\nCommentCommands, RegionCommands"]
        Describe["DescribeCommand\nwalks the tree"]
        ManCmd["ManCommand\nman, --install, --json"]
        Shared["Shared options\nCliOptions, ItemOptions, OptionNames,\nCommandNames, CliCommand"]
        SCL["System.CommandLine\n(external)"]
    end

    subgraph RUN["Running (Running/)"]
        Runner["SystemFolderRunner\nRead / Change / ChangeThisMachine /\nChangeNotes / Run"]
        TextForms["Text forms\nScopeText, LinkText, SessionToken, PlanChoice,\nOptionalText, CommandCall"]
        ManPageBox["ManPage\nreads and installs vizarchitect.1"]
        AuthorFinder["GitNoteAuthorFinder\nIGitConfig, ProcessGitConfig\n(the app's INoteAuthorFinder)"]
    end

    subgraph OUT["Output (Output/, Text/)"]
        Mapper["OutputMapper\nDTO → output record"]
        Writer["AnswerWriter\nJSON or --text, exit codes"]
        Records["Output records\n*Output, ErrorOutput, ErrorKinds"]
        CliTextBox["CliText\nevery message the app prints"]
    end

    subgraph CORE["Core.Api / Core (src/Core)"]
        Api["ISystemSessions / IOpenSystem\n(VizArchitect.Core.Api)"]
        CoreImpl["VizArchitect.Core\nSystemSessions, OpenSystem, EditLock"]
    end

    Folder[("System folder\n+ .vizarchitect.lock\n(plan files hold comment threads)")]
    Git[["git\n(optional; author's email)"]]
    Settings[("Machine code location settings")]
    Docs[("docs/ beside the app\nreference docs, vizarchitect.1")]
    UserMan[("~/.local/share/man/man1")]

    Program --> Startup
    Program --> Tree
    Tree --> Groups
    Tree --> Describe
    Tree --> ManCmd
    ManCmd --> Runner
    ManCmd --> ManPageBox
    ManPageBox --> Docs
    ManPageBox -->|"--install"| UserMan
    Groups --> Shared
    Tree -.->|"built on"| SCL
    Groups --> Runner
    Groups --> TextForms
    Groups --> Mapper
    Groups --> CliTextBox
    Runner --> Api
    Runner --> Writer
    Mapper --> Records
    Writer --> Records
    Api -.->|"implemented by"| CoreImpl
    Startup -.->|"registers"| CoreImpl
    CoreImpl --> Folder
    CoreImpl --> Settings
    Startup -->|"creates, passes as NoteAuthorFinder"| AuthorFinder
    CoreImpl -->|"via INoteAuthorFinder"| AuthorFinder
    AuthorFinder -.->|"starts git config user.email"| Git
```

**Caveats baked into this diagram:**
- `SystemCommands` and `LockCommands` also call `ISystemSessions` directly (to create a system,
  and to start and end a session); every other command reaches Core only through
  `SystemFolderRunner`.
- Each run handles one command and exits. The runner opens the system for that command, closes it
  afterwards (letting go of a one-off command's edit lock), and nothing is kept between runs except
  the files: the system folder, its lock file and the settings file.
- `comment` writes go through `SystemFolderRunner.ChangeNotes`: no edit lock, no session and no
  save. Core writes the plan file's threads straight away, so they work while the desktop holds the
  lock. Core asks `GitNoteAuthorFinder` (through `INoteAuthorFinder`) who the author is, which may
  start `git`.
- Parsing, `--help` and typo suggestions come from System.CommandLine (external); the app only
  turns a parse error into a `usage` answer.
- `man` without `--json` is the one command that prints something other than a JSON answer on
  success.

## Request Flow Example — Add a component in a session

One concrete command, `vizarchitect component add billing --name Billing --session <token>`, traced
from `Program.Main` through Core to the system folder and back to standard output.

```mermaid
sequenceDiagram
    participant Agent
    participant Prog as Program
    participant Tree as CommandTree
    participant Cmd as ComponentCommands (add)
    participant Opts as CliOptions
    participant Run as SystemFolderRunner
    participant Sess as ISystemSessions (SystemSessionsApi)
    participant Open as IOpenSystem (OpenSystemApi → OpenSystem)
    participant Map as OutputMapper
    participant Out as AnswerWriter

    Agent->>Prog: vizarchitect component add billing --name Billing --session t
    Prog->>Tree: Run(args, Console.Out)
    Tree->>Cmd: System.CommandLine invokes the add action
    Cmd->>Opts: CallFrom(parseResult)
    Note over Opts: session from --session, else VIZARCHITECT_SESSION
    Cmd->>Run: Change(call, AddComponent, answer)
    Run->>Sess: Open(folder, "t")
    Sess-->>Run: open system, editing as session t
    Run->>Open: AddComponent(billing, "Billing", null)
    Note over Open: EditLock.Take: refreshes t's lock, or throws EditLockedException
    Run->>Open: Save(null)
    Run->>Open: Close()
    Run->>Map: ComponentOf(the new component)
    Run->>Out: Ok(result)
    Out-->>Agent: { "ok": true, "result": { "component": { ... } } }, exit 0
    Note over Run,Out: EditLockedException → kind "locked" with the holder; DomainRuleException → "rule"
```

Real files behind each hop:
- Entry point: `src/Apps/VizArchitect.App.Cli/Program.cs`
- Command tree: `src/Apps/VizArchitect.App.Cli/Commands/CommandTree.cs`
- Command: `src/Apps/VizArchitect.App.Cli/Commands/ComponentCommands.cs`
- Shared options and session token: `src/Apps/VizArchitect.App.Cli/Commands/CliOptions.cs`, `src/Apps/VizArchitect.App.Cli/Running/SessionToken.cs`
- Runner: `src/Apps/VizArchitect.App.Cli/Running/SystemFolderRunner.cs`
- Core.Api implementation: `src/Core/VizArchitect.Core/ApiAdapters/SystemSessionsApi.cs`, `src/Core/VizArchitect.Core/ApiAdapters/OpenSystemApi.cs`, `src/Core/VizArchitect.Core/Editing/OpenSystem.cs`, `src/Core/VizArchitect.Core/Editing/EditLock.cs`
- Output: `src/Apps/VizArchitect.App.Cli/Output/OutputMapper.cs`, `src/Apps/VizArchitect.App.Cli/Output/AnswerWriter.cs`

This example doesn't read code: `code generate` and `code refresh-all` take the same path, but
Core reads the build units through the C# adapter (`VizArchitect.CodePort.Net`) before saving.
