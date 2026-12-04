# API contract: VizArchitect.App.Cli (`map show`, `flow show`) [CHANGED]

Every command still takes `--system`, `--text` and `--plan` / `--no-plan`. Answers keep the
`{ ok, result }` / `{ ok: false, error: { kind, message } }` shape.

```text
map show [--scope <scope>] [--open <box>]... [...existing options] [--diffs-only]   [CHANGED]
  --diffs-only: only diff boxes, boxes a changed line joins to one, and boxes holding those
  result: CodeMapOutput (unchanged) ; BoxOutput + hasLeftOutNeighbors bool (only with --diffs-only)
  errors: usage, rule (+ "Diffs only needs an open plan." with --diffs-only and no plan), folder

flow show <member> [--platform-libraries] [--diffs-only]                              [CHANGED]
  result: FlowOutput (unchanged) ; FlowNodeOutput + hasLeftOutNeighbors bool (only with --diffs-only)
  errors: usage, rule (+ "Diffs only needs an open plan."), folder
```

`find` and the `list` verbs don't change (request Q13).
