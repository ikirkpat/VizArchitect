# VizArchitect.App.Cli: command contract changes

```text
code generate <build-unit>... [CHANGED]
  options: --parallel <int>        [NEW]  ≥ 1; overrides this machine's generation limit for this run
  stdout:  unchanged (one answer)
  stderr:  "[done/total] Name · Stage …"   (was [number/total])
  errors:  usage failure when --parallel < 1 or not an integer [NEW]; rest unchanged

code refresh-all [CHANGED]
  options: --parallel <int>        [NEW]  as above
  (rest as code generate)
```
