# D2: What does `vizarchitect man` print?

## Decision (2026-12-01)

Decided: The page on its own ([raw-page.md](raw-page.md)), amended: by default `vizarchitect man`
prints only the roff text; with a new `--json` option it prints the usual
`{ ok: true, result: { page } }` answer (and `--text` then works as for any command). Failures
and `man --install` answer in JSON as usual. Near the top of the page (the first DESCRIPTION
paragraph) a line tells agents that `vizarchitect man --json` gives the page as a JSON answer.

## What this decision is solving

`vizarchitect man` prints the man page, and `vizarchitect man --install` installs it (request
OQ7). Every other command prints one JSON answer.

| Today | Where |
|---|---|
| Every answer is `{ ok, result }` or `{ ok, error }`, JSON unless `--text` | `src/Apps/VizArchitect.App.Cli/Output/AnswerWriter.cs:48` |
| The interface convention: "Every answer has one shape" | `docs/architecture/components/vizarchitect-app-cli/conventions.md` (Interface Design) |

## Fixed whatever is picked

- The page printed is the roff text of `vizarchitect.1`, read from `docs/` beside the app.
- `man --install` prints a normal JSON answer: `{ installedTo, manPath }`, or a failure.
- A missing page file is a `disk` failure.

## The question

> "Does `vizarchitect man` print the page inside the usual JSON answer, or print the page on its own?"

## Why it matters

The CLI's interface convention says every answer has one shape, so an agent can always parse
what it gets. A man page is long text, and putting it in a JSON string means it's full of `\n`
and escaped quotes. Printing it on its own is easier to read but breaks the convention for one
command.

## Options

| Option | File | Summary | Convention it breaks |
|---|---|---|---|
| Inside the JSON answer | [json-answer.md](json-answer.md) | `{ ok: true, result: { page: "<roff>" } }`, like every command | None |
| The page on its own | [raw-page.md](raw-page.md) | Prints the roff text and nothing else, like `git help` | "Every answer has one shape" |

## Recommendation

**Inside the JSON answer.** Agents are the only readers (OQ6), and they handle a JSON string
easily. Keeping one answer shape means no special case in the docs, in `describe`, or in the
agent's own code. The page on its own becomes the better choice if people start reading it at
the terminal, but they would use `man vizarchitect` for that anyway.
