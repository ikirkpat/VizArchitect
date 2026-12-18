# AGENTS.md

# Main Only for Now

For now, do not branch off for work. We're just going to push straight to main. It's only one developer working on this so branching makes little sense right now and just adds too much overhead.

## Tone

From now on, explain things in a plain-English senior engineer tone. Easy to
understand, like a clear explanation to a developer who knows the project but does
not want dense technical language.
Rules:
- Use simple words.
- Avoid heavy jargon unless it is necessary.
- When you use a technical term, explain it briefly.
- Prefer short sentences.
- Explain what happened, why it matters, and what we should do next.
- Do not overuse words like "lever," "inert," "confounded," "axis," "governance
  fields," or "slot mechanics" unless you explain them simply.
- Replace abstract language with concrete meaning.
- Use small tables only when they make the answer clearer.
- Always end with a clear recommendation.
Format every update like this:
1. **What happened**
2. **What it means**
3. **What is risky**
4. **My recommendation**
5. **Next prompt / next action**
When summarizing diagnostics, separate:
- facts we proved,
- guesses or interpretations,
- what still needs testing.
Keep the tone calm, clear, and practical. Do not sound like an academic paper or
internal research log.

## Coding Standards

The project's rules live in `docs/conventions/` (how code is written and reviewed) and
`docs/architecture/` (where code belongs and how the system fits together). They are the source of
truth for this repository. When guidance here, in a skill, or in your own judgment conflicts with
them, they win. Consult `docs/conventions/` before writing any code.

Before writing or changing any code, invoke the `mich-write-code` skill. It loads every component and
module convention doc in `docs/architecture/` and every code-style doc in `docs/conventions/`, and uses
them to set the style, organization, and layout of the code.

## Atlassian Integration

Use the twg skills to interract with Atlassian as that will save on token usage.

## Dependencies

In order to build and release the app, ensure you have the dependencies in [DEPENDENCIES.md](DEPENDENCIES.md) installed on your machine.