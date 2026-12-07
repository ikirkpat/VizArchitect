# Class diagram: VizArchitect.App.Cli

```mermaid
classDiagram
  direction LR

  namespace Commands {
    class CodeCommands {
      BuildMove() [CHANGED: --parent full ref, --remove-unused-links]
      -ParentOf(text) CodeBoxRef [CHANGED: node, build unit or package; none = the item's own top]
    }
    class OptionNames {
      RemoveUnusedLinks "--remove-unused-links" [NEW]
    }
    class ResultFields {
      Moved: box, addedLinks, unusedLinks, removedUnusedLinks [NEW]
    }
  }

  namespace Output {
    class MovedOutput {
      <<record>> [NEW]
      Box BoxOutput?
      AddedLinks IReadOnlyList~LinkOutput~
      UnusedLinks IReadOnlyList~LinkOutput~
      RemovedUnusedLinks bool
    }
    class OutputMapper {
      +Moved(box, check, removed) MovedOutput [NEW]
    }
    class LinkOutput
  }

  namespace Text {
    class CliText {
      MoveParentOption [CHANGED], RemoveUnusedLinksOption [NEW], MovedResult [NEW]
    }
  }

  class IOpenSystem {
    <<interface>>
    CodeMoveCheckFor(node, toParent)
    MoveCodeNode(node, toParent, removesUnusedLinks)
  }

  CodeCommands --> IOpenSystem
  CodeCommands --> OutputMapper
  OutputMapper --> MovedOutput
  MovedOutput --> LinkOutput
  CodeCommands --> OptionNames
  CodeCommands --> CliText
```

**Notes**

- `--parent` is read by `ScopeText.ParseBox`: a `node:…` reference names its owner, so it can be in
  another build unit or package; `build-unit:<component>/<id>` or `package:…` means that owner's
  top; a component is refused (`usage`). With no `--parent`, the item goes to the top of its own
  owner, as today.
- The command asks `CodeMoveCheckFor` first, inside the same open-act-close run, to know the links
  the move adds and leaves unused; a refusal still comes from `MoveCodeNode` as a `rule` failure.
  Nothing changes between the two calls, so `MoveCodeNode` reuses the check's work (D4).
- `docs/cli/commands.md` and the man page (`docs/cli/vizarchitect.1`) are updated for the new
  option and answer.
