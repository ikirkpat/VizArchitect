# Flow: Check the move (request 3)

Both reads run on any thread (D3). They read the `ReadSnapshot` taken on the last `Changed`, so
the desktop runs them in the background.

## Every target at once, on Cut

```mermaid
flowchart LR
  subgraph App[Desktop, background]
    Ask[CodeMoveTargetsFor node]
  end
  subgraph Api[ApiAdapters/OpenSystemApi]
    Ask --> Snap[read = snapshot]
  end
  subgraph Systems
    Snap --> Targets[read.Shown.PlannedCodeMoveTargetsFor owner, key]
    Targets --> Graph[BuildUnitDependencies.Of and CodeMoveLinks.Of: once]
    Graph --> Each[per code box and owner top]
    Each --> Verdict[CodeMoveVerdictFor: see below]
  end
  Verdict --> Dto[CodeMoveTargetsDto: reason or null per target]
  Dto --> App
```

## One target, with its links, on Paste

```mermaid
flowchart LR
  subgraph App[Desktop background, or command line]
    Ask[CodeMoveCheckFor node, toParent]
  end
  subgraph Api[ApiAdapters/OpenSystemApi.PrepareMove]
    Ask --> Snap[read = snapshot]
    Keep[lastMove = MovePreparation, D4]
  end
  subgraph Systems
    Snap --> Verdict[read.Shown.CodeMoveVerdictFor]
  end
  Verdict --> Keep
  Keep --> Dto[CodeMoveCheckDto]
  Dto --> App
```

## The one rule (D5)

Every caller (the move inside the plan merge, the one-target check, each target of the
every-target check) asks the same function.

```mermaid
flowchart LR
  subgraph Systems[SoftwareSystem.CodeMoveVerdictFor]
    V[owner, key, toOwner, toParent, deps, moved] --> R[CodeMoveRefusalOf: kind fits, not inside itself, no same name or key]
    R -- reason --> Out[CodeMoveVerdict: RefusedReason]
    R -- ok --> Same{same owner?}
    Same -- yes --> Ok[CodeMoveVerdict: allowed, no links]
    Same -- no --> After[deps.WithMove moved, owner, toOwner]
    After --> Loop[Loop via LinkPaths.Find]
    Loop -- path --> Named[RefusedReason: This would make a loop: A → B → A.]
    Loop -- none --> Links[LinksNeeded, LinksUnused]
  end
```

Nothing is applied or saved, and nothing is copied. The write (`MoveCodeNode`) is still the final
word: its own merge refuses the move if something changed since the snapshot.
