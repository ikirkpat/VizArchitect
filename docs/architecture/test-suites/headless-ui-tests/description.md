# Description

What the headless UI tests exist to prove, how much of the system one test covers, and when to
add new ones.

## Purpose

A headless UI test exists to prove that a real window is wired to its view model correctly. View
model unit tests can all pass while the window is still broken, for example when a binding has
a typo or a menu item points at the wrong command. These tests catch that. They check:

1. **File menu items and their enabled state** — the menu shows the right items, and each one
   is greyed out or clickable at the right time (for example, Save is disabled while no system
   is open).
2. **Dialogs** — a user action opens the right dialog, and what the user enters there reaches
   the view model.
3. **The window title's unsaved mark** — the title gains its star when there is unsaved work,
   and loses it after a save.
4. **The map's boxes** — the map shows a box for each component the view model holds.
5. **The save/discard/cancel prompt** — leaving with unsaved work asks the user, and each answer
   does what it should (for example, Cancel keeps the window open).

Don't use headless UI tests for logic the view model unit tests already cover, such as every
branch of a command or a domain rule. Those belong in [Unit Tests](../unit-tests/README.md).
How Core's JSON store reads and writes files is proven by
[Integration Tests](../integration-tests/README.md); a headless UI test only uses that store
when an action saves or opens a system.

## Granularity

One test covers one user action through a real window: for example, File → New system, or
closing the window with unsaved work. The window, its XAML, its bindings, the view models, and
Core are all real. Only the OS-level dialogs are faked: file pickers and message boxes go through
the `ScriptedDialogService` fake from `tests/Apps/VizArchitect.App.Desktop.Tests`, whose answers
the test queues up in advance. Where an action saves or opens a system, Core's real JSON store is
used against a temporary folder.

One test per action's main path is normal. Edge cases and other branches go in the unit tests.

## When to use

Add a headless UI test for each user action that adds or changes a menu item, a dialog, how the
window title behaves, or what the map shows. Write one test per action, covering its main path.
Don't add one for logic that the view model unit tests already cover.
