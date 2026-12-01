# Open Questions

Ambiguities and findings surfaced while documenting the VizArchitect command-line app's component
structure. These are observations from reading code, not confirmed facts — worth raising with
the team rather than treating as settled.

- **`patterns list` prints less than the designed contract.** The design asks for each pattern's
  source → target point pairs, whether it blocks loops and what it rolls up into, and each kind's
  target points. `IOpenSystem` only gives patterns' IDs and names (`IntegrationPatterns`) and the
  source points on a kind (`SourcePointsOn`), so `PatternCommands` prints `{ patterns: [{ id, name }],
  points: [{ itemKind, sourcePoints }] }`. Printing the rest needs new Core.Api reads.
- **`describe` writes `isRequired`, not `required`.** The design's contract shows
  `{ name, required, description }`; the record follows the repo's rule that booleans start with
  `is` (`ParameterOutput.IsRequired`). Worth confirming which the agent-facing shape should be.
- **`lock` reports `since` from the app's own clock.** `ISystemSessions.StartEditSession` returns
  only the token, so `LockCommands` prints `DateTimeOffset.Now` as `since`; the lock record's own
  `since` is set a moment earlier by Core.
- **`IOpenSystem.FolderChanged` has no listener yet.** Core raises `Changed` and then
  `FolderChanged` after reading the folder again; both apps react to `Changed`, so nothing
  subscribes to `FolderChanged` (`src/Core/VizArchitect.Core.Api/IOpenSystem.cs`).
- **Each command starts a folder watcher and a heartbeat it barely uses.** `OpenSystem` starts
  both on open; the runner closes the system when the command ends, so they live only for one
  command. Harmless, but a `FileSystemWatcher` per run is work a one-shot command doesn't need.
