# Description

What the integration tests exist to prove, how much of the system one test
covers, and when to add new ones.

## Purpose

An integration test exists to prove that `VizArchitect.Core`'s code that touches the disk really
works against real files:

1. **Save and open round trip.** What `JsonSystemFolderStore` saves, it opens again unchanged —
   the system, its components, and their details. The same goes for `JsonCodeLocationSettings`:
   a code location stored for a system folder comes back when asked for.
2. **The exact file layout on disk.** A saved system folder has its system file, `<system-id>.vas`, at its root and one
   `components/<component-id>.json` file per component. Other tools and people read these files,
   so their names, places, and contents are checked directly, not only through the store.
3. **Reading real code.** The C# adapter (`VizArchitect.CodePort.Net`) and the TypeScript adapter
   (`VizArchitect.CodePort.TypeScript`) read the right public nodes, both parents, calls
   (including through hidden members), inheritance, project references, touched package nodes
   and method flows from a real project.

These tests are not for domain rules or view models — those belong in
[Unit Tests](../unit-tests/README.md). They are not for windows, menus, or dialogs — those belong in
[Headless UI Tests](../headless-ui-tests/README.md).

## Granularity

One test class covers one file-backed class in `VizArchitect.Core` (`JsonSystemFolderStore` or
`JsonCodeLocationSettings`). Everything is real: the class under test, the JSON it writes, and the
file system. Nothing is faked — each test gets its own empty temporary folder and works in it. A
test calls one or two methods on the class (for example, save then load) and then checks the
result and the files on disk. For the C# and TypeScript adapters, one test is one adapter read of
one sample project.

The line with the unit suite: the unit suite tests Core's rules and editing logic with fakes for
the store and settings (`FakeSystemFolderStore`, `FakeCodeLocationSettings`). This suite tests the
real store and settings classes that those fakes stand in for.

## When to use

Add an integration test for any new or changed code in `VizArchitect.Core` that reads or writes
files — the code in its `Storage` and `Settings` folders — and for any new or changed code in a
language adapter (`VizArchitect.CodePort.*`) that reads real code from disk. Don't add one for domain rules or view
models (those go in the unit suite) or for windows (those go in the headless UI suite).
