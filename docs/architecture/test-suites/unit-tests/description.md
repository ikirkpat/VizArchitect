# Description

What the unit tests exist to prove, how much of the system one test
covers, and when to add new ones.

## Purpose

A unit test exists to prove that the logic inside one class is right, on its own:

1. **Core's domain rules hold** — for example, which IDs and names are valid, and that a
   `SoftwareSystem` can't be built with a blank name. Every branch of a rule, including the ones
   that reject input, can be checked quickly here.
2. **`OpenSystem` tracks pending changes correctly** — applying a change adds it to the pending
   list and raises `Changed`, and saving sends the right files to the store, then empties the
   pending list (or keeps it when the store fails).
3. **The desktop view models behave right** — command states (can Save run?), the window title,
   what the user is asked through the dialog service, and what happens for each answer, including
   cancel and errors.

These tests are not for:

- **Reading or writing real files on disk** (the JSON folder store, the machine settings). That's
  what [Integration Tests](../integration-tests/README.md) are for.
- **Real Avalonia windows** — bindings, menus, and dialogs as the user sees them. That's what
  [Headless UI Tests](../headless-ui-tests/README.md) are for.

## Granularity

One test class covers one class: a Core domain type, `OpenSystem`, or one view model. That class
is real; everything it talks to through a port (an interface it depends on, like the system folder
store, the code location settings, or `IDialogService`) is a hand-written fake. Other plain domain
types it uses (IDs, names, `SoftwareSystem`) are real, since they're cheap and have no side
effects. Expect several tests per class: one per rule, branch, or user answer.

Where the line falls:

- If the test needs a real file or folder, it belongs in the integration suite.
- If the test needs a real window, control, or binding, it belongs in the headless UI suite.

## When to use

Add a unit test for any new or changed logic in a single class in `VizArchitect.Core` or
`VizArchitect.Domain.Common` (tested in `VizArchitect.Core.Tests`), or in a view model in
`VizArchitect.App.Desktop`, or a command or output mapping in `VizArchitect.App.Cli` (tested in
`VizArchitect.App.Cli.Tests`). Don't use this suite for file I/O against the real disk
(that goes in the integration suite) or for real Avalonia windows (that goes in the headless UI
suite).
