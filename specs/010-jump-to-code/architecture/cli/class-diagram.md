# CLI class diagram (VizArchitect.App.Cli)

```mermaid
classDiagram
  direction LR
  namespace Commands {
    class MapCommands {
      [CHANGED]
      map show result shape lists `code`
    }
  }
  namespace Output {
    class OutputMapper {
      [CHANGED]
      BoxOf maps box.Spot → CodeOutput
    }
    class BoxOutput {
      [CHANGED]
      +Code CodeOutput?
    }
    class CodeOutput {
      [NEW] record
      +File string?
      +Path string?
      +Line int?
      +Problem string?
    }
  }
  namespace Text {
    class CliText {
      [CHANGED]
      map show result text
    }
  }
  namespace CoreApi {
    class IOpenSystem {
      <<interface>>
      +CodeMapFor() box.Spot
    }
  }
  MapCommands --> IOpenSystem
  MapCommands --> OutputMapper
  OutputMapper --> BoxOutput
  BoxOutput --> CodeOutput
  MapCommands --> CliText
```

The command-line app never starts an editor and never reads the editor pick.
