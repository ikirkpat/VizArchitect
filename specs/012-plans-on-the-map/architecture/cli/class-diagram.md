# CLI class diagram

```mermaid
classDiagram
  direction LR

  namespace Running {
    class PlanChoice {
      <<NEW static>>
      EnvironmentVariable = VIZARCHITECT_PLAN
      From(option, isNoPlan, environment) ItemId?
    }
    class SessionToken {
      <<static>>
    }
    class CommandCall {
      <<CHANGED record>>
      FolderPath
      IsText
      Output
      SessionId
      PlanId
    }
    class SystemFolderRunner {
      <<CHANGED>>
      Read(call, answer)
      Change(call, change, answer)
      Open(call, sessionId): + OpenPlan(call.PlanId)
      Answer(): planId on Ok and Fail
    }
    class ScopeText {
      <<CHANGED static>>
      ParseBox()
      ParseOwner()
      ParseLinkEnd(): + node: ends
    }
  }

  namespace Commands {
    class CliOptions {
      <<CHANGED>>
      Plan: --plan (recursive)
      NoPlan: --no-plan (recursive)
      CallFrom(parseResult)
    }
    class SystemCommands {
      <<CHANGED>>
      show: + plans, plan, changes
      edit: + --start-plan, --plan-new-id, --plan-title, --plan-description, --plan-link, --delete-plan
      revert NEW
    }
    class ComponentCommands {
      <<CHANGED>>
      revert NEW
    }
    class BuildUnitCommands {
      <<CHANGED>>
      move NEW
      revert NEW
    }
    class ExternalSystemCommands {
      <<CHANGED>>
      revert NEW
    }
    class LinkCommands {
      <<CHANGED>>
      add/remove: code ends under a plan
      revert NEW
    }
    class CodeCommands {
      <<CHANGED>>
      add, edit, move, remove, kinds NEW
      revert NEW
    }
    class PackageCommands {
      <<NEW>>
      add, edit, remove, revert
    }
    class CommandTree {
      <<CHANGED>>
      + package group
    }
    class DescribeCommand {
      <<CHANGED>>
      + --plan, --no-plan, planId, planStatus, planProblem
    }
  }

  namespace Output {
    class AnswerWriter {
      <<CHANGED>>
      Ok(result, isText, planId)
      Fail(error, isText, planId)
    }
    class OkAnswer {
      <<CHANGED record>>
      Ok
      PlanId
      Result
    }
    class FailAnswer {
      <<CHANGED record>>
      Ok
      PlanId
      Error
    }
    class OutputMapper {
      <<CHANGED>>
      + planStatus, planProblem on every item
    }
    class PlanStatusText {
      <<NEW static>>
      Of(PlanStatusDto) string[]
    }
    class PlanOutput {
      <<NEW record>>
    }
    class PlanSummaryOutput {
      <<NEW record>>
    }
    class PlanChangeOutput {
      <<NEW record>>
    }
    class PlanningKindOutput {
      <<NEW record>>
    }
  }

  namespace CoreApi {
    class IOpenSystem {
      <<interface>>
      OpenPlan()
      Plans
      PlanChanges
      RevertPlanItem()
    }
  }

  CliOptions ..> PlanChoice
  CliOptions --> CommandCall
  PlanChoice .. SessionToken : same pattern
  SystemFolderRunner --> IOpenSystem
  SystemFolderRunner --> AnswerWriter
  AnswerWriter --> OkAnswer
  AnswerWriter --> FailAnswer
  SystemCommands --> SystemFolderRunner
  ComponentCommands --> SystemFolderRunner
  BuildUnitCommands --> SystemFolderRunner
  ExternalSystemCommands --> SystemFolderRunner
  LinkCommands --> SystemFolderRunner
  CodeCommands --> SystemFolderRunner
  PackageCommands --> SystemFolderRunner
  CodeCommands ..> ScopeText
  LinkCommands ..> ScopeText
  OutputMapper ..> PlanStatusText
  OutputMapper --> PlanChangeOutput
  OutputMapper --> PlanOutput
```

**Notes**

- `PlanChoice.From` returns null when `--no-plan` is given, else the `--plan` value, else
  `VIZARCHITECT_PLAN`, trimmed, or null when blank, the same way `SessionToken.From` reads
  `VIZARCHITECT_SESSION`. `--plan` and `--no-plan` together are a usage error.
- `SystemFolderRunner` puts the plan ID on the answer as soon as it's known, before the system
  opens. So a failure while opening (no such folder, no such plan, locked) still carries `planId`.
- `system edit --start-plan` starts and opens the new plan (ignoring `VIZARCHITECT_PLAN`), and its
  answer's `planId` is the new plan's ID. `--start-plan` together with `--plan` is a usage error.
- Under a plan, `planStatus` is a JSON array of lower-case strings on every item (`["unchanged"]`
  included). With no plan, it's left out, so today's answers don't change.
- In text mode, an answer under a plan starts with a line `plan: <id>`.
