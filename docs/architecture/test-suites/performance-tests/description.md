# Description

What the performance tests exist to prove, how much of the system one test
covers, and when to add new ones.

## Purpose

A performance test exists to prove that one of the map's slow actions stays fast enough on a
system the size of MiRead, with a plan open:

1. **Working out call targets** from a method under a plan takes 0.5 s at most.
2. **A component's code map** takes 1 s at most.
3. **A plan change, followed by the shown level's code map**, takes 1 s at most.
4. **A method flow** of up to 200 nodes takes 1 s at most
   (`MethodFlowFor_AFlowOfUpTo200Nodes_TakesOneSecondAtMost`, on
   `SeasonalReadingPlan.CorrectGoals`, whose flow is 201 nodes with platform libraries
   hidden).
5. **A flow edit under a plan, followed by the method flow**, takes 1 s at most
   (`FlowEditUnderPlan_ThenMethodFlowFor_TakesOneSecondAtMost`: adding a step with
   `AddFlowStep`, then reading the flow again with `MethodFlowFor`).
6. **Taking in a build unit's code with about 100,000 code links** (as many as MiRead's backend
   tests) takes 0.2 s at most (`CodeLinkTimingTests`). This runs on every load and refresh. It is
   built in the test, not read from the sample, because the sample has no build unit that big.
7. **Where a cut code item may go** takes 0.5 s at most
   (`CodeMoveTargetsFor_ATypeInMiRead_TakesHalfASecondAtMost`: `CodeMoveTargetsFor` on a type of
   `SisAdaptersBuildUnitId`, the same build unit as working out call targets).
8. **A code item's move to another build unit, followed by the shown level's code map**, takes
   1 s at most (`MoveCodeNodeToAnotherBuildUnit_ThenCodeMapFor_TakesOneSecondAtMost`: `MoveCodeNode`
   of a type into another build unit of MiRead, then `CodeMapFor` of its new build unit).

The first three targets come from bug 001 (the map froze on these actions), recorded in
`specs/bugs/001-map-freezes-on-actions/request.md`; the method flow targets come from request 015
(`specs/015-method-flow-diagram/request.md`); the code move targets from request 019
(`specs/019-move-code-between-parents/request.md`). They are for a Release build, which is why the suite
is only run in Release.

The saved MiRead sample has no method flows, so the two flow tests start from
`MiReadCopy.OpenRefreshed()`, which reads all of MiRead's code again from the folder the
`MIREAD_SOURCE` environment variable names, and fails when it isn't set.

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
