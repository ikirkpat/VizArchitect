# Request 010: Reference docs for the command-line app

**Source:** reported directly.

> Create a set of documents that describe the interface of the CLI so that agents using it can
> reference that document for knowledge about how to use the tool. This should include a man
> document like the man pages in Linux tools.

**Absolute terms:** none found, so none were clarified. ("The interface of the CLI" is read as
the whole of what an agent sees: its commands, options, answers, failures and the edit lock. OQ3
settles what the set covers.)

**Product context:** request 009 added the command-line app, made for AI agents. It already
describes itself: its `describe` command lists every command with its arguments, options and an
outline of what it prints, and `--help` works on every command. What's missing is reference
material that explains the app as a whole: how commands fit together, how the edit lock and
sessions work, what each answer field and failure means, the exit codes, and worked examples.
This request adds that set of docs, written for AI agents, including a true man page, and makes
`describe` richer. The product has no installer, so the app itself installs its man page.

## Breakdown

Marks: **A** already in the product, **B** in the product but needs to change, **C** not in the
product.

1. **How will an agent find the reference docs?**
   In two places (OQ1): they ship with the app, and the same docs are kept with the project's
   docs. **C**
   1. *How will the docs ship with the app?*
      As files beside the app (OQ8). **C**
   2. *How will the agent know the docs exist and where they are?*
      The man page names the folder beside the app that holds the other docs (OQ8). `describe`
      and `--help` point to the man page and that folder (OQ5). **B**: they point nowhere today.

2. **How will an agent read the man page?**
   As a true man page: `man vizarchitect` opens it, like any Linux tool (OQ2). It has the usual
   sections: NAME, SYNOPSIS, DESCRIPTION, COMMANDS, OPTIONS, EXIT STATUS, ENVIRONMENT, FILES,
   EXAMPLES, SEE ALSO. **C**
   1. *How will the man page get onto the machine?*
      The app installs it: `vizarchitect man --install` puts it where `man` finds it, for the
      user running the command (OQ7). **C**
      1. *What if the install fails?* The agent gets the reason, in the same form as any other
         failure. **B**: the failure form exists; this is a new cause.
   2. *How can an agent read it without installing it?*
      `vizarchitect man` prints it (OQ7). **C**
   3. *What will the man page cover?*
      The app as a whole: what it's for, how to call it, the options every command takes
      (`--folder`, `--text`, `--session`), the command groups, the exit codes (0 worked, 1 failed,
      2 the command line was wrong), the session setting read from the environment, the lock file
      in the system folder, where the other docs are, and a few short examples. **C**

3. **How will an agent look up one command?**
   In the command reference: one entry per command, saying what it does, its arguments and
   options (which are required), what it prints, the failures it can give, and an example
   (OQ3). **C**
   1. *How is this different from `describe`?*
      `describe` gives the name, arguments, options and the outline of what each command prints.
      **A**. The reference adds worked examples and explains when to use each command. **C**
   2. *What will `describe` add?*
      The meaning of each field in a command's answer, and the failures that command can give
      (OQ5). **B**

4. **How will an agent understand the answers it reads?**
   In the answers and failures reference (OQ3).
   1. *The answer shapes:* every result's fields, which are optional, and what they mean. **C**
      (the outlines exist in `describe`; their meaning is written nowhere today)
   2. *The failures:* each failure kind (`rule`, `folder`, `locked`, `disk`, `usage`), what
      causes it, and what the agent should do next. **C**
   3. *The exit codes:* 0, 1 and 2, and which failures give which. **C**
   4. *JSON or readable text:* the docs show JSON answers only. `--text` is mentioned once, as
      readable output meant for a person (OQ6). **C**

5. **How will an agent learn to do a whole task, not just one command?**
   In short how-to guides (OQ3): create a system; look around the map; start a session, make
   changes, end it; read build units' code; deal with a "locked" failure. Examples show the
   commands and their JSON answers (OQ6). **C**
   1. *How will it learn the edit lock rules?*
      A guide on the edit lock: one app at a time may change the system; a session runs from
      `lock` to `unlock`; a change outside a session holds the lock only while it runs; a session
      lapses after 10 minutes with no command; the desktop can take over a session. **C** (the
      rules are in the product; they're written only in the request and domain docs today)

6. **How will the docs stay true when the app changes?**
   They're written by hand, and whoever changes a command, option, answer or failure updates the
   docs and `describe`'s text with it (OQ4). **C**

## Domain model

| Concept | Documented? |
|---|---|
| System, System Folder, Edit Lock, Code Location | Documented (`map/`, `storage/`); used, not changed |
| Component, Build Unit, External System, Integration, Integration Pattern, the integration points, the code-level items | Documented; named in the docs, not changed |
| Reference docs, man page, command reference, answers and failures reference, how-to guide | Documents about the product, not domain concepts |
| Command, option, answer, answer field, failure kind, exit code | Parts of the command-line app's interface, not domain concepts |
| AI agent | An outside user of the product, as in request 009; not a domain concept |

### Behavior

**Find the docs (1)**
- *Relationships:* the app **ships with** the docs; the project **keeps** the same docs; the man
  page and `describe` **point to** the folder that holds them.
- *Policies:* the docs beside the app and in the project are the same docs.

**Read the man page (2)**
- *Relationships:* an agent **prints** or **installs** the man page through the app; `man`
  **opens** the installed page; the man page **summarizes** the whole app and **points to** the
  other docs.
- *Policies:* it follows the usual man page sections. The install is for the user running it
  only. A failed install gives the reason in the usual failure form.
- *Events:* once installed, `man vizarchitect` opens it.

**Look up a command (3) and understand answers (4)**
- *Relationships:* each command reference entry **describes** one command; `describe`
  **explains** each answer field and **lists** each command's failures; the answers and failures
  reference **explains** every answer shape, failure kind and exit code.
- *Policies:* every failure kind is explained with what to do next. Exit code 2 is only for a
  wrong command line; 1 for any other failure. Examples show JSON only.

**Do a task (5)**
- *Relationships:* a how-to guide **walks through** several commands in order.
- *Policies:* the edit lock rules are stated the same way the domain docs state them.
- *Events:* when an agent starts a session, it holds the lock until it ends it, 10 minutes pass
  with no command, or the desktop takes over.

**Stay true (6)**
- *Policies:* the docs say what the app actually does.
- *Events:* when a command, option, answer or failure changes, its docs and `describe`'s text
  change with it, by hand.

## Domain changes

None. The request adds documents about the command-line app and makes its self-description
richer. It doesn't add, rename, redefine or retire any domain concept.

## Non-functional requirements

- **Enough on its own:** an agent can learn to use the app from these docs, without reading the
  product's code or other project docs (implied by "agents can reference that document for
  knowledge about how to use the tool").
- **Accurate:** the docs and `describe` match what the app actually does: the same command names,
  options, answer shapes, failure kinds and exit codes.
- **No admin rights to install:** installing the man page works for the user running the command,
  without needing admin rights (from OQ7's answer).

## Open questions

- **OQ1** (breakdown 1): Where should the docs live, so an agent can find them?
  - **Answer:** Both: shipped with the app, and kept with the project's docs.
- **OQ2** (breakdown 2): Should the man page be a true man page that the `man` command opens, or
  a document laid out like a man page?
  - **Answer:** A true man page that `man vizarchitect` opens.
- **OQ3** (breakdown 3–5): What makes up the set besides the man page?
  - **Answer:** The proposed set: the man page (the whole app, in brief); a command reference (one
    entry per command); an answers and failures reference (every answer shape, failure kind and
    exit code); and how-to guides for common tasks, including the edit lock and sessions.
- **OQ4** (breakdown 6): How should the docs be kept true as the app changes?
  - **Answer:** Written by hand only; kept up to date by whoever changes the app.
- **OQ5** (breakdown 1.2, 3.2): Should the app's own `describe` and `--help` change too?
  - **Answer:** Yes: they point to the docs, and `describe` also gives the meaning of each answer
    field and the failures each command can give.
- **OQ6** (breakdown 2, 3, 4.4, 5): Are the docs only for AI agents, or for people too?
  - **Answer:** Agents only. Examples show JSON answers; `--text` is mentioned once.
- **OQ7** (breakdown 2.1, 2.2; raised by OQ1 and OQ2): The product has no installer. How does the
  man page get onto a machine so `man vizarchitect` opens it?
  - **Answer:** The app installs it: `vizarchitect man --install` puts it where `man` finds it,
    for the user running it. `vizarchitect man` alone prints it.
- **OQ8** (breakdown 1.1, 1.2; raised by OQ1): How does an agent open the other docs from
  wherever the app runs?
  - **Answer:** They ship as files beside the app, and the man page says where they are.

## Completion checks

- [x] C1 every breakdown question has an answer, or an open question that asks for it.
- [x] C2 every domain concept in the breakdown is in the **Domain model**.
- [x] C3 every concept the request adds, renames, redefines or retires is in **Domain changes**,
  and nothing else is.
- [x] C4 every open question has an answer.
- [x] C5 nothing in the outcome cites or refers to code or parts of the codebase. Everything is in
  domain language.

**Fixed while checking:**
- C2: the interface's parts (command, option, answer, answer field, failure kind, exit code) and
  the documents themselves were added to the domain model as non-concepts, so it's clear they were
  considered.
- C1: OQ1 and OQ2's answers raised OQ7 (how the man page reaches a machine with no installer) and
  OQ8 (how the other docs are opened from where the app runs), both now answered. Breakdown 2.1,
  2.1.1 and 2.2 (installing and printing the man page, and a failed install) were added from them.
- C1: OQ5's answer added breakdown 3.2 (what `describe` adds), and OQ4's answer makes the person
  changing the app keep `describe`'s text in step too, so breakdown 6 says so.
