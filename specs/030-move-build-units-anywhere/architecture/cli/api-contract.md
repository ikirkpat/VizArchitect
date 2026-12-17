# Command contract: VizArchitect.App.Cli

## `build-unit move <component> <id>` [CHANGED]

```text
Takes:   <component> <id> --to <component>   unchanged
         --session, --plan                   --plan now optional
Prints:  { buildUnit }                       unchanged; planStatus ["moved"] only under a plan
Fails:   usage, folder, disk,
         rule (no such build unit or component; ID or name taken in the target)   [CHANGED: no "open a plan first"]
         locked
```

Without `--plan`, the move changes the system as it is now and saves straight away. A build unit
already in the `--to` component is left as it is, and the answer is printed as normal.
