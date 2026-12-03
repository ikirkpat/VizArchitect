# API contract: VizArchitect.App.Cli (`flow` group) [NEW]

Every command takes `--system`, `--text`, and `--plan` / `--no-plan` as today. Answers use the
usual `{ ok, result }` / `{ ok: false, error: { kind, message } }` shape.

```text
flow show <member>                      [--platform-libraries]
  result: FlowOutput { root FlowNodeOutput, classBoxes [{ id, label, type, planStatus }] , planId }
  FlowNodeOutput: path, copyKey, kind, name, text?, uses?, classBox?, branches [{ label?, nodes [...] }],
                  loopsBackTo?, file?, line?, planStatus?, step?
  errors: usage, rule (no flow, not refreshed), folder

flow add <member> --kind <kind> [--uses <box>] [--text <text>] [--name <name>]
                  [--parent <step>] [--branch <n>] [--after <step>]          (plan only)
flow edit <member> <step> [--uses <box>] [--text <text>] [--name <name>]     (plan only)
flow move <member> <step> [--parent <step>] [--branch <n>] [--after <step>]  (plan only)
flow remove <member> <step>                                                  (plan only)
flow revert <member> <step>                                                  (plan only)
  result: none (write); errors: usage, rule (no plan, step or place gone), locked, folder
```

`<member>` and `<box>` are written as code boxes are today (`CodeBoxes`). `kind` is
`member-use`, `decision`, `loop`, `try-block`, `exit` or `inner-function`. A "calls" link added or
removed with a step is reverted with the existing `link revert`.
