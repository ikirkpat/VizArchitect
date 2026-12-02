# Description

What the performance tests exist to prove, how much of the system one test
covers, and when to add new ones.

## Purpose

A performance test exists to prove that one of the map's slow actions stays fast enough on a
system the size of MiRead, with a plan open:

1. **Working out call targets** from a method under a plan takes 0.5 s at most.
2. **A component's code map** takes 1 s at most.
3. **A plan change, followed by the shown level's code map**, takes 1 s at most.

The targets come from bug 001 (the map froze on these actions), recorded in
`specs/bugs/001-map-freezes-on-actions/request.md`. They are for a Release build, which is why
the suite is only run in Release.

These tests are not for checking what the map shows: a performance test only checks that the
result isn't empty. What the map holds belongs in [Unit Tests](../unit-tests/README.md). Reading
real code and files belongs in [Integration Tests](../integration-tests/README.md). How the window
behaves while an action runs (the loading bar, which clicks are taken) belongs in
[Headless UI Tests](../headless-ui-tests/README.md).

## Granularity

One test times one action, called once through `IOpenSystem`, after one warm-up call where the
action has one (so the first-call cost of loading code isn't counted). Everything is real: the
C# adapter, `AddVizArchitectCore`, the JSON store, and a full copy of the MiRead system in its
own temporary folder. Nothing is faked. One test per timed action is normal.

## When to use

Add a performance test whenever an operation you add or change could noticeably affect performance on large systems.
