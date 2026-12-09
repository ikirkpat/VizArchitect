# D4 option B: Core reads git's files

## Changes

| Layer | File | Change |
|---|---|---|
| Core Planning/Feedback | `INoteAuthorFinder` [NEW] | Same as option A |
| Core Settings | `GitConfigFileAuthorFinder` [NEW] | Finds the repository's `.git` (or a worktree's `gitdir:`), reads `config`, then `$XDG_CONFIG_HOME/git/config` and `~/.gitconfig`, then the login name |
| Core ApiAdapters | `ServiceCollectionExtensions` | Registers it |

## Trade-offs

- ✅ No outside program; works without git installed.
- ⚠️ Copies part of git's rules; `[include]`, `[includeIf]` and system-wide settings are easy to
  miss, so the email can differ from what git uses.
- ⚠️ More code to keep right, and to test against real files.

## Class diagram

```mermaid
classDiagram
  class INoteAuthorFinder {
    <<interface>>
    +AuthorFor(codeLocation) NoteAuthor
  }
  class GitConfigFileAuthorFinder
  INoteAuthorFinder <|.. GitConfigFileAuthorFinder
```

## Flow: finding the author

```mermaid
flowchart LR
  A[PlanNotes] --> B[GitConfigFileAuthorFinder]
  B --> C[(repo .git/config)]
  B --> D[(~/.gitconfig)]
  B --> E[login name]
```
