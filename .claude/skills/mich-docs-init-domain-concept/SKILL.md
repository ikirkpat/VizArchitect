---
name: mich-docs-init-domain-concept
description: Generates the domain doc for one domain concept by filling in the project's own docs/domain/concept.md.template (whatever sections the team has given it) as the concept's own file in its domain area's folder, docs/domain/<area>/<concept-name>.md (a category with slashes, like Assessment/Benchmarks, is a hierarchy of folders: docs/domain/assessment/benchmarks/<concept-name>.md), and adds the concept and its relationships as a plain OWL class to docs/domain/ontology.ttl. Researches the concept in priority order across domain code, Confluence, project docs, data, UI, API, and the rest of the code. Requires the concept (a name, a description, or a code class name) and its domain area category. Use when documenting a domain concept for the first time.
argument-hint: "<concept name | description | class name> <domain area category, e.g. Assessment/Benchmarks>"
metadata:
  author: "MiCH Development"
user-invocable: true
disable-model-invocation: false
---

# Mich Docs Init: Domain Concept

Research one domain concept across the project and write its doc in the domain docs, so that
someone working on the product understands what the concept means to the business. The project's
concept template decides what the doc covers. Each concept gets its own file, in a folder for its
domain area. Don't skip steps.

## User Input

```text
$ARGUMENTS
```

The input **MUST** supply both:

- **The concept** — given as one of:
  - a **name**, e.g. `Benchmark Assessment`;
  - a **description**, e.g. "the test every student takes three times a year to check they're on
    track";
  - a **code class name**, e.g. `BenchmarkAssessment` or `BenchmarkAssessmentEntity`.
- **The domain area category** — the area the concept belongs to, e.g. `Assessment`. Slashes mark
  a hierarchy of areas, from the broadest to the narrowest: `Assessment/Benchmarks` is the
  Benchmarks area inside the Assessment area.

If either one is missing, **stop and ask for it**. When the category is missing, list the areas
already in `docs/domain/README.md` or under `docs/domain/` (if any) so the user can pick one or
name a new one, but don't pick one for them. Don't infer either input from the conversation, the open file, or the
repository layout.

## The Template

Each concept doc starts from `docs/domain/concept.md.template`.

The template belongs to the project, not to this skill. The development team extends and changes
it, so it alone decides which sections a concept doc has, what order they're in, and what each one
holds. Read it fresh every run and follow it as written. Don't add sections it doesn't have, drop
or rename sections it does, or fall back on a section this skill or another project's docs use.
Where this skill mentions a kind of content (other names, rules, code locations, related
concepts, sources), that applies only if the template has a place for it.

A template is Markdown with placeholders wrapped in double curly braces, `{{like this}}`.
Everything outside double braces is **static content**: copy it through exactly as written. A
placeholder is **a prompt, not a value**: it says what to write in that spot. Text inside
`(ex. ...)` is an example from another project; never copy it unless it's true for this concept.
A placeholder that says to remove itself when it doesn't apply is removed along with its
`(ex. ...)` text. Replace or remove every placeholder, and leave no prompt text behind.

If `docs/domain/concept.md.template` doesn't exist, stop and say that the domain concept template
is missing from the project's docs.

## The Concept File

Every concept gets its own file, named after the concept, in a folder for its domain area.

Work out the file's path from the category and the concept's name (the name the doc's heading
uses, see [Rules](#rules)). Turn each into kebab-case: lowercase, with spaces and underscores as
hyphens. Split the category on `/` and trim each part; each part is a folder, nested from the
broadest area to the narrowest, all under `docs/domain/`. The concept's file goes in the last
folder:

| Category | Concept | File |
|----------|---------|------|
| `Enrollment` | Enrollment Period | `docs/domain/enrollment/enrollment-period.md` |
| `Assessment` | Assessment | `docs/domain/assessment/assessment.md` |
| `Assessment/Benchmarks` | Benchmark Assessment | `docs/domain/assessment/benchmarks/benchmark-assessment.md` |

A concept that belongs to a parent area as a whole goes in the parent's folder, beside the child
areas' folders. The file is the filled-in template and nothing else.

## Where to Look

A concept can show up in many parts of the project, and they don't always agree. Search these
sources in this order. When two sources disagree about what the concept *means*, the earlier one
wins, and the disagreement is a finding (see [Rules](#rules)):

1. **Domain code** — domain assemblies, projects, or directories (e.g. `*.Domain`, `Domain/`,
   `Core/`, `Business/`): the entity or value type, its invariants and validation, and the
   domain services that act on it.
2. **Confluence** — the project's dedicated Confluence space, if it has one. Use the `twg` and
   `twg-confluence` skills to search it for pages about the concept.
3. **Project docs** — other documentation in the repository: `docs/` (including existing
   `docs/domain/` files and `docs/architecture/`), READMEs, specs under `specs/`, and ADRs.
4. **Data code** — data assemblies or directories: tables, entities, migrations, and
   repositories that store the concept, and the columns and constraints that encode its rules.
5. **UI code** — UI assemblies or directories: how the concept is shown to users, its labels and
   wording, and the screens that create or change it.
6. **API code** — API assemblies: the endpoints, contracts, and DTOs that present the concept to
   the UI or to service clients, and the names they use for it.
7. **Anywhere else in the code** — background jobs, integrations, imports and exports, reports,
   and tests (test names often state a rule plainly).

What the concept *means* comes mainly from sources 1–3. Sources 4–7 mostly tell you where the
concept lives in the code and what else it's called; use them for meaning only when the earlier
sources say nothing.

## Rules

- **Describe the domain, not the code.** Where the template asks what the concept is or how it
  behaves, answer as the business sees it. Put class names, tables, and endpoints only where the
  template asks for code.
- **Only state what a source supports.** Every rule, name, path, class, and relationship must
  come from something you read. Don't fill a gap with what this kind of concept usually means in
  other products.
- **Name the concept in domain language.** When given a class name, the concept's name in the
  doc (and its file name) is the name the business uses (from Confluence, docs, or the UI). If
  the template has a place for other names, record the class name there if it differs.
- **Disagreements are findings.** When sources disagree about what the concept means, what it's
  called, or a rule it follows, write what the highest-priority source says and record the
  disagreement as an open question (see step 6). When the code uses one name for two different
  concepts, say so in the doc if the template has a place for it, and in the report either way.
- **If you can't determine something**, write `TBD` with a short note on what's missing and where
  it would be found, or what to ask the user.
- **Don't edit source code or the template.** Only write and edit the docs named below.

## Steps

### 1. Read the existing domain docs

Read `docs/domain/README.md`, `docs/domain/concept.md.template`, the existing concept docs under
`docs/domain/` (at least every one in the given area and its parent areas, and the heading and
first paragraph of the rest), `docs/domain/ontology.ttl` if it exists, and
[Ontology Format](ontology-format.md). Also read the project's `CLAUDE.md`/`AGENTS.md`.

From these, note:
- each section and placeholder in the template, what it asks for, and which sources in
  [Where to Look](#where-to-look) are likely to answer it — this is your research list;
- the concepts already documented, so the new doc can link them and doesn't duplicate one;
- the format existing concept docs follow, so the new one matches.

If the concept already has a doc anywhere under `docs/domain/`, under its own name or another,
stop and say where. Ask whether to replace that doc, or to move it if it's in a different area than
the one given. (Some projects keep several concepts in one older area file; an entry in one of
those counts too.)

### 2. Pin down the concept

Turn the input into a concept you can search for:

- **Name** — search the domain code and docs for it and its obvious variants (singular and
  plural, with and without spaces).
- **Description** — find the code and docs that match it, starting in the domain code. If more
  than one concept could fit, stop, list the candidates with where each lives, and ask which one
  to document.
- **Class name** — find the class. If it's outside the domain code (an entity, DTO, or view
  model), find the domain type it represents, if there is one, and document that concept.

If the input bundles more than one concept (e.g. a class that models two business things), stop,
say what you found, and ask which one to document. Document one concept per run.

If you can't find the concept anywhere in the project, say so, and ask whether to document it from
the input alone as a concept not yet in the code.

### 3. Find the Confluence space

Look for a dedicated Confluence space for this project recorded in `CLAUDE.md`, `AGENTS.md`, or
`docs/`. If none is recorded, ask the user once whether the project has one and
what its key or URL is. If it doesn't, or Confluence can't be reached, skip it and say so in the
report. Only search that one space, never the whole Confluence site.

### 4. Research the concept

Go through [Where to Look](#where-to-look) in order. For each source, gather what each template
placeholder asks for, noting where you found it so it can be cited.

Whatever the template asks for, also note:
- the concept's **relationships** to other concepts (the concepts it contains, belongs to,
  specializes, or replaces, and how many of each), which steps 6 and 7 and the report use;
- **disagreements** between sources, which become open questions.

Read enough of each layer to see the concept's real shape, not just its type declaration: how it's
created, changed, and checked.

### 5. Write the concept doc

1. Work out the concept file's path (see [The Concept File](#the-concept-file)), now that the
   concept's name is settled. If a file already exists at that path, stop and ask whether to
   overwrite it.
2. Copy `docs/domain/concept.md.template` to that path, creating any folders it needs.
3. Fill in every placeholder from what you found, following [The Template](#the-template).
   Wherever the doc names another concept that's documented in `docs/domain/`, link it with a
   relative link to its file. Name concepts that aren't documented yet without a link.

### 6. Update the other docs

Only touch what concerns this concept, and keep each file's existing static text and formatting.
If a file doesn't exist, skip it and say so in the report.

- **`docs/domain/README.md`** — add the concept to the README's list of concepts, under its
  area, in the form the README describes or its existing bullets use. If the area (or any parent
  area) isn't listed yet, add it the same way.
- **Related concept docs** — if the template has a section for relationships to other concepts,
  add the inverse relationship to that section in each related concept's doc that has it (e.g.
  **belongs to** here means **has many** or **has one** there), unless it's already listed. Don't
  otherwise change those docs.
- **`docs/architecture/open-questions.md`** — add a bullet for each disagreement or unresolved
  finding, naming the concept and the sources involved.

### 7. Add the concept to the ontology

Add the concept to `docs/domain/ontology.ttl` as OWL, following
[Ontology Format](ontology-format.md). If the file doesn't exist, create it from the header
there. In short:

- add the concept as a class under its area, with its name as the label and a one-sentence
  definition from its doc as the comment;
- add its **is a** links as `rdfs:subClassOf`, and each of its other relationships to a concept
  already in the file as one object property, drawn once, in the direction the format gives;
- use only the constructs the format allows. Never use unions, restrictions, or any other OWL
  construct it lists as not to use, even where it would be more precise: the file is meant to be
  read as a simple diagram by people who don't know OWL. Leave anything the format can't express
  to the concept's doc.

Don't change other concepts' classes, except to add a relationship to this concept.

### 8. Check your work

- No `{{...}}` placeholders or `(ex. ...)` examples are left in the doc, and the static content
  matches the template.
- The doc is at the path the category and concept name map to, and it's listed under its area
  in `docs/domain/README.md`.
- Every path in the doc exists, and every class, table, and endpoint named is real.
- Every relative link resolves.
- Every statement in the doc traces to a source you read, and if the template has a place for
  sources, each one is listed there.
- The doc has exactly the template's sections, in the template's order.
- `ontology.ttl` passes the checks in [Ontology Format](ontology-format.md#checking-the-file),
  and its class and relationships for this concept match the doc.

## Report

Reply with:
- the concept file you created, and the other files you updated, including what you added to
  `ontology.ttl`;
- the concept's name as documented, and the input it came from if they differ;
- the sources you used, and any you skipped (such as Confluence) and why;
- each `TBD` you left and what would resolve it;
- the open questions you recorded, one line each;
- related concepts that aren't documented yet, as candidates to document next.
