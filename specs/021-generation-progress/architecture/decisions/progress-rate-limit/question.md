# D3: Where does the "no more than about once a second" rule for members live?

## Decision (2026-12-11)

Neither option, amended: the user dropped the rule. There's no rate limit anywhere. Core passes
every report on, the CLI writes a line for every stage start and every member, and the desktop
shows the latest member as it changes. The request's OQ6 answer and its non-functional requirements were updated
to match. To keep the desktop's UI thread from being flooded ("showing progress doesn't make
generating noticeably slower"), the desktop keeps only the latest report and posts at most one
update to the UI thread at a time. That isn't a rate rule: the screen just skips reports that
were replaced before it could draw them.

## What this decision is solving

The C# adapter reaches tens of thousands of members in a big run. The request says: every stage
start is shown, but a member is shown no more often than about once a second (OQ6), and the
desktop must not change too fast to read. Something has to drop most member reports.

| Today | Where |
|---|---|
| `CodeGeneration` already takes a clock, `Func<DateTimeOffset> now` | `src/Core/VizArchitect.Core/Generating/CodeGeneration.cs:35` |
| Product rules live in Core; the apps only parse, call and show | CLI conventions, "Thematic Rules"; desktop conventions, the same |

## What's fixed whatever is picked

- Stage starts always pass.
- A member report passes only if at least 1 second has gone by since the last member that passed.
- The adapter reports every member; it doesn't throttle.

## The question

> "Should Core drop the extra member reports before they reach the apps, or should each app drop
> them itself?"

## Why it matters

The app conventions say product rules live in Core. "How often progress is shown" is a rule from
the request (OQ6), shared by both apps. Doing it in Core also means tens of thousands of reports
are never posted to the desktop's UI thread. Both options are allowed.

## Options

| Option | File | Summary |
|---|---|---|
| A. In Core | [in-core.md](in-core.md) | `GenerationProgressGate` in `Generating/`, using `CodeGeneration`'s clock |
| B. In each app | [in-each-app.md](in-each-app.md) | the desktop and CLI each drop reports themselves |

## Recommendation

**A.** It's one rule for both apps, it sits in one tested place, and it keeps the UI thread quiet.
B would be better if the apps needed different rates. Nothing in the request asks for that.
