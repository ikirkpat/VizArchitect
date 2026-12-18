# VizArchitect.App.Cli: command contract changes

```text
system show [CHANGED]
  prints: { id, name, description?, lastRefreshedAt?, codeLocation?,
            codeArtifacts: "machine" | "systemFiles"   [NEW]
            codeArtifactsFolder?: string               [NEW]  this machine's folder; machine only }
  (options and failures unchanged)

system create / system edit [CHANGED: prints the same new fields]
  (system create makes a This machine only system; its default folder is recorded at create)

code generate / code refresh-all
  unchanged contract; artifacts are saved where the system's choice says
```
