# Flow: 1. The TypeScript adapter ships with the app

```mermaid
flowchart LR
  subgraph Build[build / publish]
    B1[dotnet build] --> B2[BuildReader target NEW: npm ci, esbuild]
    B2 --> B3[typescript-reader/reader.js in output]
    B3 --> B4[single-file publish keeps typescript-reader/ on disk CHANGED]
  end
  subgraph Startup[App startup]
    S1[App.CreateMainWindow] --> S2[AddCSharpCodeAdapter]
    S1 --> S3[AddTypeScriptCodeAdapter NEW]
    S3 --> S4[ICodeAdapter: TypeScriptCodeAdapter]
    S3 --> S5[ICodePlanningHelp: TypeScriptPlanningHelp]
    S1 --> S6[AddVizArchitectCore]
  end
  subgraph Core
    S6 --> C1[gets every ICodeAdapter, ICodePlanningHelp]
  end
  B4 --> S1
```
