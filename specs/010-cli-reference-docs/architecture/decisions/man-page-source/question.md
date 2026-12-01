# D1: What is the man page written in?

## Decision (2026-12-01)

Decided: Hand-written roff ([hand-written-roff.md](hand-written-roff.md)).

## What this decision is solving

The man page must be a true man page that `man vizarchitect` opens (request OQ2), written and kept
up to date by hand (OQ4), and kept with the project's docs (OQ1).

| Today | Where |
|---|---|
| No man page, and no docs for the command-line app outside its own `describe` | `src/Apps/VizArchitect.App.Cli/Commands/DescribeCommand.cs:9` |
| No build step besides `dotnet build`; no packaging or CI | `docs/architecture/services.md:10` |
| Every other doc in the project is Markdown | `docs/` |

## Fixed whatever is picked

- The installed page is a roff file named `vizarchitect.1` (section 1: user commands), because
  that's what `man` reads.
- It's in `docs/cli/` with the rest of the set, and copied beside the app on build.
- It's written by hand. Nothing is built from `describe`.

## The question

> "Do we write the man page in roff directly, or in Markdown that a tool turns into roff on build?"

## Why it matters

`docs/conventions/service-architecture.md` asks before adding projects or build pieces. A
converter adds a tool every build machine needs. Hand-written roff needs no tool, but it's a
less familiar format to edit, and it's the one file in `docs/` that isn't Markdown.

## Options

| Option | File | Summary |
|---|---|---|
| Hand-written roff | [hand-written-roff.md](hand-written-roff.md) | Write `vizarchitect.1` in roff (`man` macros) by hand |
| Markdown, converted on build | [markdown-converted.md](markdown-converted.md) | Write `vizarchitect.1.md`; the build runs pandoc to make `vizarchitect.1` |

## Recommendation

**Hand-written roff.** The page is short, it changes only when the app's commands do, and roff's
`man` macros are simple enough to edit by hand. It keeps the build free of outside tools,
which matters while there's no CI or packaging. Markdown with a converter becomes the better
choice if the man page grows large or there end up being several of them.
