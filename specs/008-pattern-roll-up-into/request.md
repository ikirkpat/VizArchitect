# Request: Let each pattern name the pattern its links roll up into

**Source:** reported directly

> Add a config to each pattern that lets the creator of the pattern designate what a lower pattern
> rolls up into. So in this case, all of our code-level calls and implements/inheritance
> connections would roll up into the "package reference" connection. This will replace the generic
> roll up at the build unit level that already exists.

Feedback, added after the first round of questions:

> I want to replace the generic rollup in the code level view with this:
>
> All code-level rollups should be configured to a new pattern called "references" that can attach
> to any code-level node and can be recursive. Then, this new references pattern will roll up into
> the build-unit's "package reference" pattern so the end result is similar to what we just built
> but with an official pattern in between instead of a patched up "generic" connection. To
> facilitate this, make it so that connections roll up even if the parent connection hasn't been
> explicitly created. So these "references" connections won't ever be explicitly drawn but only
> shown in rollup situtations.

Background, from looking at the MiRead sample system: on the Core Backend component's level, 33 of
its 44 pairs of linked build units show two lines between them. One is the "package reference"
link the project file declares. The other is the plain, unlabeled line that rolls up the calls,
inherits and implements links found in the code between the two build units. Both say the same
thing: one build unit uses the other. The user wants one line. Inside a build unit's code, the
same plain line joins closed namespaces, folders, files and types; the user wants a real pattern
there too.

**Clarified terms:**

- "**each** pattern" means every pattern has the setting, and it may be left empty.
- "**all** code-level rollups" means every link found in code (calls, inherits, implements) whose
  ends are hidden inside closed boxes, on every level: inside a build unit's code and between
  build units. Built-in roll-ups: "calls", "inherits" and "implements" → "references" →
  "package reference"; "package reference" and "calls out to" → nothing.
- "**any** code-level node" means every namespace, code folder, code file, type and member, in the
  system's code and in external packages. "References" may also join one of those to a build unit
  or an external package, but at least one end must be code-level (OQ10).
- "**recursive**" means "references" works at every nesting depth and doesn't block loops: two
  boxes may reference each other, and a box may reference one inside or around it (OQ11).
- "**won't ever** be explicitly drawn" means no one makes a "references" link by hand and the code
  never finds one. "References" lines exist only as roll-ups.

## Breakdown

1. **How will a pattern say what its links roll up into?**
   Each pattern has a "rolls up into" setting naming one other pattern, or nothing. — **C**
   1. **How will the setting get into the system for the built-in patterns?**
      The product sets it: "calls", "inherits" and "implements" roll up into "references";
      "references" rolls up into "package reference"; "package reference" and "calls out to" roll
      up into nothing. Users can't change built-in patterns. — **C**
   2. **How will the setting get into the system for patterns users define?**
      Whoever creates the pattern picks it when they create it. Users can't define patterns yet,
      so this waits for that work; the setting just has to be there for it. — **C** (deferred)
   3. **Which patterns may be named?**
      Any other pattern, or none. The named pattern may itself roll up into another, making a
      chain, but following the chain must never lead back to where it started; a pattern can't
      roll up into itself (OQ1). — **C**
   4. **How will users see the setting?**
      They don't need to today: built-in patterns are hidden from users. — **A** (patterns aren't
      shown)
2. **How will the "references" pattern get into the system?**
   It comes built in, like the other five patterns. — **C**
   1. **Which points does it pair?**
      Its own new pair, "referrer" → "referenced" (OQ13). — **C**
      1. **Which items have those points?**
         Every namespace, code folder, code file, type and member, in the system's code and in
         external packages, and every build unit and external package. — **C**
      2. **Does that change what "calls" can join?**
         No. "Calls" keeps "reference" → "target", on types and members only. — **A**
      3. **Will users be offered "referrer" when they draw a link by hand?**
         No. A point is offered only if a pattern that can be made explicitly uses it. — **C**
   2. **What can a "references" line join?**
      Any two of those items, as long as at least one end is code-level (a namespace, code
      folder, code file, type or member). Two build units or external packages are never joined
      by "references"; that's what "package reference" is for (OQ10). — **C**
   3. **Does it block loops?**
      No. Two boxes may reference each other, at any depth (OQ11). — **C**
   4. **How will "references" links be made?**
      They never are. Each pattern says whether its links are **explicit** (made by hand or found
      in code, like every pattern today) or **roll-up only**. "References" is roll-up only: users
      can't add one by hand, the code never finds one, and it appears only as rolled-up lines.
      — **C**
   5. **How will a "references" line look?**
      Labeled "references", with an open arrowhead and a count of the links rolled up into it.
      — **C**
3. **How will a hidden link pick the line it rolls up into?**
   Today, links found in code that start or end inside a closed box roll up into one plain line
   per pair of shown boxes, with no label, no count and an open arrowhead, and the line's menu has
   Show Breakdown. — **B**
   1. **Which pattern does the line take?**
      The link climbs its pattern's roll-up chain, starting with the pattern its pattern names,
      and stops at the first pattern that can join the two shown boxes. If none can, or its
      pattern names nothing, it rolls up into the plain line as today (OQ5, OQ6). — **C**
   2. **What does that give with today's built-in patterns?**
      | Shown boxes | Line |
      |---|---|
      | Two code-level boxes (namespaces, folders, files, types, members), anywhere | "references" |
      | A code-level box and a build unit or external package, such as a namespace inside an expanded build unit and another, closed build unit | "references" |
      | Two build units, or a build unit and an external package | "package reference" |

      The plain line never appears for the built-in patterns, on any level (OQ7, OQ10). — **C**
   3. **Does a rolled-up line need a saved link of its pattern to exist?**
      No. A rolled-up line is drawn whether or not a link of its pattern was ever made. For
      "references" there never is one. — **C**
   4. **What about links whose own two ends are the shown boxes?**
      Unchanged: they keep one labeled line per pattern, with a count. — **A**
4. **How will a rolled-up "package reference" line meet the saved "package reference" links?**
   1. **What if a saved "package reference" link joins the same two build units in the same
      direction?**
      The rolled-up links join that line, so the pair shows one line, not two. — **C**
   2. **What if two saved "package reference" links join them, one "package manager → package"
      and one "source reference → source code"?**
      The rolled-up links are copied onto both lines. They're two real references, and any code
      link could go through either; the product can't tell which (OQ2). — **C**
   3. **What if no saved "package reference" link joins them?**
      A "package reference" line is still drawn, made only from the rolled-up links. — **C**
      1. **How will the user know the project file is missing a reference?**
         Between two build units, the line carries a warning that the code uses a build unit no
         "package reference" link joins it to. A line into an external package never warns, since
         packages don't have saved links, and a "references" line never warns (OQ3). — **C**
5. **How will a rolled-up "package reference" line look?**
   Like any "package reference" line: the pattern's name as its label and the pattern's
   arrowhead, plus a count of the code links rolled up into it (OQ4). — **C**
6. **How will users see what went into a rolled-up line?**
   Through Show Breakdown in the line's menu (OQ8, OQ12). — **B** (Show Breakdown exists on the
   plain line only)
   1. **On a "references" line?**
      How many of its links follow each found pattern, for example "calls: 12, implements: 1".
      — **C**
   2. **On a "package reference" line?**
      The saved link, if the line has one, then each pattern the links climbed through with its
      count, and the found patterns under it, for example "source reference → source code (saved),
      references: 2007 (calls: 2004, inherits: 3)". — **C**
7. **How will users act on a line that holds both a saved link and rolled-up links?**
   Its menu offers Remove Integration, for the saved link, and Show Breakdown (OQ9). — **C**
   1. **What happens after the user removes the saved link?**
      The link is removed, but the code still uses the other build unit, so the line stays as a
      rolled-up "package reference" line, now with the missing-reference warning (4.3.1). — **C**
   2. **Can the user remove a line made only from rolled-up links, such as any "references"
      line?**
      No. Its links come from the code; it offers Show Breakdown only, as the plain line does
      today. — **A**
8. **How will a map stay right when the code or links change?**
   As today: lines are worked out again each time the level is drawn, from the saved links and
   the code found in the last refresh. — **A**

## Domain model

| Concept | Status | Meaning in this request |
|---|---|---|
| Integration Pattern | documented | Gains a "rolls up into" setting: one other pattern, or none, possibly forming a chain that never loops. Gains whether its links are explicit or roll-up only, and whether it needs a code-level end. Gains a sixth built-in pattern, "references". Built-in roll-ups: calls, inherits, implements → references → package reference; package reference and calls out to → none. |
| References (pattern) | new instance of a documented concept | A built-in, roll-up-only Integration Pattern pairing "referrer" → "referenced", joining any two code-level items, or a code-level item and a build unit or external package, never blocking loops, never made by hand or found in code; seen only as rolled-up lines. |
| Integration | documented | Links found in code whose ends are hidden are drawn under the first pattern in their roll-up chain that can join the shown boxes, sharing a line with any saved links of that pattern there. No link ever follows "references". |
| Source Integration Point | documented | Gains built-in point "referrer", on every namespace, code folder, code file, type, member, build unit and external package. "Reference" is unchanged. |
| Target Integration Point | documented | Gains built-in point "referenced", on the same items. "Target" is unchanged. |
| Build Unit | documented | Unchanged in meaning; gains the "referrer" and "referenced" points; one end of "package reference" and mixed "references" lines. |
| External Package | documented | Unchanged in meaning; gains the "referrer" and "referenced" points; can be the end of a rolled-up "package reference" or "references" line. |
| Namespace, Code Folder, Code File | documented | Gain the "referrer" and "referenced" points; ends of "references" lines. |
| Type, Member | documented | Gain the "referrer" and "referenced" points; where found links start and end. |
| Rolled-up line, plain line, breakdown, missing-reference warning | not concepts (display only) | How the map draws links whose ends are hidden. Never saved. |

### Behavior

**Set a pattern's roll-up (1)**
- Relationships: an Integration Pattern rolls up into at most one other Integration Pattern.
- Policies: **only** another pattern, or none; **never** itself, and **never** a chain that comes
  back to where it started. Built-in patterns are set by the product **only**.
- Events: none; the setting comes with the pattern.

**Join items with "references" (2)**
- Relationships: "references" pairs the "referrer" Source Integration Point with the "referenced"
  Target Integration Point, on Namespaces, Code Folders, Code Files, Types, Members, Build Units
  and External Packages.
- Policies: **only if** at least one end is code-level. It's roll-up only: **never** made by hand
  or found in code. Loops are allowed. Its points are **never** offered for drawing a link by hand,
  since no explicit pattern uses them.

**Draw a rolled-up line (3, 4, 5)**
- Relationships: Integrations found in code between Types and Members, whose ends are hidden in
  shown boxes, are drawn as a line between those boxes under the first Integration Pattern in
  their roll-up chain that can join them. Between Build Units, a "package reference" line is
  shared with every saved Integration of that pattern joining the same two Build Units in the same
  direction.
- Policies: **if** no pattern in the chain can join the boxes, the links roll up into the plain
  line. A line is drawn **whether or not** a saved link of its pattern exists. **If** two saved
  links of the pattern join the boxes, the rolled-up links are counted on both. **If** no saved
  link joins two Build Units, the line warns; lines into External Packages and "references" lines
  **never** warn. Links whose own ends are the shown boxes aren't rolled up.
- Events: **when** a level is drawn, its lines are worked out again.

**Show a line's breakdown (6)**
- Relationships: lists the line's saved Integration, if any, each pattern its links climbed
  through with a count, and the found patterns under each with their counts.

**Remove a saved link from a shared line (7)**
- Relationships: removes the saved Integration only; the rolled-up Integrations stay.
- Policies: the line stays **if** rolled-up links remain, and then carries the warning.
- Events: **after** the removal, the level is drawn again.

## Domain changes

| Change | Concept | From | Doc updates |
|---|---|---|---|
| Redefines | Integration Pattern | 1, 2, 3.1 | See below. |
| Redefines | Integration | 2.4, 3, 4, 6, 7 | See below. |
| Redefines | Source Integration Point | 2.1.1 | See below. |
| Redefines | Target Integration Point | 2.1.1 | See below. |
| Redefines | Type, Member | 2.1.1 | See below. |
| Redefines | Namespace, Code Folder, Code File, External Package | 2.1.1 | See below. |

"References" is a new built-in pattern, not a new concept: it's an instance of Integration
Pattern, so it's documented in that concept's doc, like the other five.

**Integration Pattern** (`integration/integration-pattern.md`):
- **Concept doc**: "Five patterns come built in" becomes "Six patterns come built in", adding
  "and "references", which pairs "referrer" → "referenced" between code-level items, or a code-level
  item and a build unit or external package, and is seen only when links roll up". The
  description adds "Each pattern can name one other pattern its links roll up into when the map
  hides their ends inside closed boxes; the built-in "calls", "inherits" and "implements" roll up
  into "references", "references" rolls up into "package reference", and "package reference" and
  "calls out to" roll up into nothing. Each pattern's links are either explicit (made by hand or
  found in code) or roll-up only (never made, only drawn when links roll up); only "references"
  is roll-up only." **Rules** add: "A pattern rolls up into at most one other
  pattern, or none. The named pattern may roll up again, but following the chain never leads back
  to where it started, and a pattern never rolls up into itself.", "A hidden link is drawn under
  the first pattern in its roll-up chain that can join the two shown boxes; if none can, it rolls
  up into a plain line with no pattern.", "A "references" line needs at least one code-level end.
  No one makes a "references" link and the code never finds one. It doesn't block loops." and
  "Built-in patterns' roll-ups are set by the product; a user-defined pattern's creator picks its
  roll-up when patterns users define arrive."
- **Related concept docs**: none change.
- **`README.md`**: the entry becomes "how two parts work together: the source point → target
  point pairs it connects, whether it blocks loops, and the pattern its links roll up into;
  "package reference", "calls out to", "calls", "inherits", "implements" and "references" come
  built in."
- **`ontology.ttl`**: add a "rolls up into" arrow from Integration Pattern to Integration Pattern.

**Integration** (`integration/integration.md`):
- **Concept doc**: the description adds "When a link found in code has its ends hidden inside two
  shown boxes, it's drawn under the first pattern in its roll-up chain that can join them, on the
  same line as any saved links of that pattern between them; with two such saved links, it's
  counted on both. No link ever follows "references"; it's only a roll-up." **Rules** add: "A
  rolled-up "package reference" line between two build units that no saved "package reference"
  link joins carries a warning; one into an external package, and any "references" line, doesn't.",
  "Removing a saved link that shares its line with rolled-up links leaves the line, now warned."
  and "A line's breakdown lists its saved link, if any, each pattern its links climbed through with
  a count, and the found patterns under each."
- **Related concept docs**: none change.
- **`README.md`**: unchanged.
- **`ontology.ttl`**: unchanged.

**Source Integration Point** (`integration/source-integration-point.md`):
- **Concept doc**: adds the built-in point "referrer", on every namespace, code folder, code file,
  type, member, build unit and external package; it's the source point of "references". **Rules**
  add: "A point is offered for drawing a link by hand only if an explicit pattern uses it."
- **Related concept docs**: none change.
- **`README.md`**: the entry adds "'referrer' is on every code-level item, build unit and
  external package".
- **`ontology.ttl`**: unchanged, unless it records which items carry each point; then add
  "referrer" on Namespace, Code Folder, Code File, Type, Member, Build Unit and External Package.

**Target Integration Point** (`integration/target-integration-point.md`):
- **Concept doc**: adds the built-in point "referenced", on the same items; it's the target point
  of "references".
- **Related concept docs**: none change.
- **`README.md`**: the entry adds "'referenced' is on every code-level item, build unit and
  external package".
- **`ontology.ttl`**: as for Source Integration Point.

**Type** (`map/code/type.md`) and **Member** (`map/code/member.md`):
- **Concept doc**: the points rule adds "referrer" to the source points and "referenced" to the
  target points each has automatically.
- **Related concept docs**: none change beyond these files.
- **Related** (in these files): the Source and Target Integration Point entries add "referrer"
  and "referenced".
- **`README.md`**, **`ontology.ttl`**: unchanged.

**Namespace** (`map/code/namespace.md`), **Code Folder** (`map/code/code-folder.md`), **Code
File** (`map/code/code-file.md`) and **External Package** (`map/external-package.md`):
- **Concept doc**: **Rules** add "Every one has the "referrer" source point and the "referenced"
  target point automatically, used only by "references" lines when links roll up."
- **Related** (in these files): add "**has many** Source Integration Point — referrer,
  automatically" and "**has many** Target Integration Point — referenced, automatically".
- **`README.md`**, **`ontology.ttl`**: unchanged.

## Non-functional requirements

- Every level stays readable: two boxes that use each other show one labeled line, not a labeled
  line and a plain one (implied by the request; the product's core promise is readable levels, as
  in request 007).
- Drawing a level stays as fast as today on a system the size of MiRead (implied: this replaces an
  existing step rather than adding one).

## Open questions

- **OQ1** (breakdown 1.3): Can a pattern roll up into a pattern that itself rolls up into
  something, as long as the chain never loops back? Or must the named pattern roll up into nothing?
  **Answer:** Allow chains, as long as following the roll-ups never loops back.
- **OQ2** (breakdown 4.2): Two build units may have both a "package manager → package" link and a
  "source reference → source code" link between them, which today are two lines. If code links
  roll up between them too, which line do they fold into: the first one, the "source reference"
  one, or should the two saved links now share one line too?
  **Answer:** Copy the roll-up into each "package reference" line. They're distinct references,
  and any code link could come through either one; we can't tell which.
- **OQ3** (breakdown 4.3.1): When code links roll up into "package reference" between two build
  units that have no saved "package reference" link, should the line warn that the code uses a
  build unit its project file doesn't reference (like the mismatch warning)? This never happens in
  MiRead today, but it can. Calls into external packages would never warn.
  **Answer:** Yes, warn.
- **OQ4** (breakdown 2.5, 5): Does a rolled-up "package reference" line show a count of the links
  in it, like a labeled code line, or no count, like the plain line today?
  **Answer:** Show a count.
- **OQ5** (breakdown 3.1): The request says this replaces the generic roll-up at the build unit
  level. Should a pattern with an empty "rolls up into" still fall back to the plain line there
  (proposed), or should its links not be drawn at all?
  **Answer:** Fall back to the plain line.
- **OQ6** (breakdown 3.1): If "calls" rolls up into X and X rolls up into Y, does a hidden call
  between two build units become an X line (one step) or a Y line (follow the chain)?
  **Answer:** Neither, as such. A link climbs its pattern's roll-up chain to the first pattern that
  can join the two boxes shown; if none can, it falls back to the plain line. On the component
  level, calls, inherits and implements become "package reference" lines.
- **OQ7** (breakdown 3.2): On a build unit's own map, a link from a closed namespace or type inside
  it to another build unit shown at the edge rolls up today into a plain line. One end isn't a
  build unit. Does it stay plain, or roll up into "package reference" too?
  **Answer:** Stay plain. *Replaced by OQ10 after the feedback: it becomes a "references" line.*
- **OQ8** (breakdown 6): When a saved "package reference" link and rolled-up code links share a
  line, does Show Breakdown list the saved link too (for example "package reference: 1, calls:
  2004, inherits: 3"), or only the rolled-up links?
  **Answer:** List the saved link too.
- **OQ9** (breakdown 7): A shared line holds a saved link the user can remove and rolled-up links
  they can't. Does its menu offer both Remove Integration and Show Breakdown? After the saved link
  is removed, should the line stay as a rolled-up "package reference" line?
  **Answer:** The menu offers both. After the saved link is removed, the line stays as a rolled-up
  "package reference" line, with the missing-reference warning.
- **OQ10** (breakdown 2.2, 3.2): A line can run from a code-level box to a build unit or external
  package, such as a namespace inside an expanded build unit to another, closed build unit, or a
  closed namespace to a build unit at the edge of a build unit's own map. Neither "references"
  (code-level) nor "package reference" (build units) fits as first described. What should these
  lines be?
  **Answer:** "References", as long as at least one end is code-level. Two build units are still
  joined by "package reference".
- **OQ11** (breakdown 2.3): What does "recursive" mean for "references"?
  **Answer:** Loops are allowed, and it works at every nesting depth; a box may reference one
  inside or around it.
- **OQ12** (breakdown 6.2): On a "package reference" line, calls roll up through "references".
  Does Show Breakdown list the found patterns, "references" only, or both?
  **Answer:** Both, for example "references: 2007 (calls: 2004, inherits: 3)".
- **OQ13** (breakdown 2.1): Which points does "references" pair: the existing "reference" →
  "target" spread to every code-level item, build unit and external package, or a new pair of its
  own?
  **Answer:** Reuse "reference" → "target". *Revised:* "references" gets its own pair, "referrer"
  → "referenced". Reusing "reference" → "target" put the points "calls" uses on build units, which
  would let a "calls" link join build units and offer "reference" when drawing a link by hand.

## Completion checks

- [x] C1 every breakdown question has an answer, or an open question that asks for it.
- [x] C2 every domain concept in the breakdown is in the **Domain model**.
- [x] C3 every concept the request adds, renames, redefines or retires is in **Domain changes**,
  and nothing else is.
- [x] C4 every open question has an answer.
- [x] C5 nothing in the outcome cites or refers to code or parts of the codebase.

Fixed while checking (after the OQ13 revision): breakdown 2.1, the domain model, behavior and the
point doc changes now use "referrer" → "referenced"; added breakdown 2.1.3 (the new points aren't
offered for hand-drawn links), the explicit / roll-up-only setting (2.4), and the doc changes for
the items that gain the new points (Type, Member, Namespace, Code Folder, Code File, External
Package). Earlier: Source and Target Integration Point were missing from **Domain changes**;
added. The OQ7 answer conflicted with the
feedback; marked it as replaced by OQ10.
