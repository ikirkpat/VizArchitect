# VizArchitect.App.Cli Components

A [C4](https://c4model.com/) **Component**-level view of the VizArchitect command-line app (`src/Apps/VizArchitect.App.Cli`, the `vizarchitect` executable, plus the `VizArchitect.Core` module it's built on), run on the user's own machine one command at a time, by an AI agent or a person — one level deeper than the
[service-level view](../../service-level-diagram.md), which treats it as a single box.
This directory decomposes that box into the internal building blocks that collaborate inside it,
and how they're wired together.

This view covers the command-line app's own code and shows `VizArchitect.Core` as the boxes the
app calls. How Core is laid out inside, including the edit lock both apps take turns with, is in
the [VizArchitect.Core module doc](../../modules/VizArchitect.Core.md). The desktop app has its
own view: [vizarchitect-app-desktop](../vizarchitect-app-desktop/README.md). For the general code
rules, see [docs/conventions](../../../conventions/README.md); the design this code was built from
is in [specs/009-cli-for-agents](../../../../specs/009-cli-for-agents/architecture/system-architecture.md),
and the code wins where the two differ.

## Contents

- [Component Diagram](component-diagram.md) — the component/dependency diagram, plus a concrete
  request traced end-to-end through every layer. Start here.
- [Components](components.md) — reference detail for every component: what it is, what it's
  responsible for, and how it connects to its neighbors.
- [Conventions](conventions.md) — how the service's interface is designed, how its code is
  organized, and the design patterns it uses.
- [Authorization](authorization.md) — how callers are understood in terms of what they may
  access, where and how authorization checks are made, how failures are reported, and how
  it's tested.
- [Open Questions](open-questions.md) — places where the printed answers fall short of the
  designed contract, and Core.Api members nothing uses yet.

## At a Glance

The app is a thin command-line shell over `VizArchitect.Core.Api`, organized in technical-layer
folders: commands parse the command line with System.CommandLine (external), a runner opens the
system folder through Core.Api and turns Core's errors into answers, and an output layer maps
Core.Api's DTOs to the app's own records and prints them as JSON (or text).

| Layer folder | Holds |
|---|---|
| `Program.cs`, `Startup.cs` | The entry point and the composition root: Core and the C# and TypeScript adapters in a DI container, the rest built with `new`. |
| `Commands/` | The command tree: one class per item group building its System.CommandLine commands, plus the options every command shares. |
| `Running/` | Running a command against a system folder (`SystemFolderRunner`), reading the command line's own text forms (scopes, link ends, the session token), and reading or installing the man page (`ManPage`). |
| `Output/` | The output records the app prints, `OutputMapper` (DTO → record), `AnswerWriter` (JSON or text, exit codes) and the error kinds. |
| `Text/` | `CliText`: every description and message the app itself prints. |

The app's reference docs (a man page, a command reference, an answers and failures reference, and
how-to guides) are in `docs/cli/`, copied beside the executable as `docs/` on build.
