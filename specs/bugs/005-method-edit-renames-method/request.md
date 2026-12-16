# Request: editing a member from the code keeps its signature unless the planner changes it

**Source:** reported directly (bug 005, `symptoms.md` and `root-cause.md` in this folder)

A planner with a plan open edits a method that came from the code, `DisplayText(string, string)` on
`DisplayFormatting` in the MiRead sample, and changes only its description, in either the desktop
app or the command-line app. The method must keep its name, its parameters and its identity. The
plan records only the new description, only `DisplayFormatting` shows as modified, and none of the
method's callers (the two `Compose` methods, their lines into `DisplayFormatting`, and the steps in
their method flows that use `DisplayText`) is marked. Today the plan also records a new name,
`DisplayText()`, and a new identity, as though the planner had removed both parameters, and every
caller of the method is marked modified.

When a planner opens a member from the code to edit it, its parameters and return type from the
code are shown filled in, ready to change, just as for a member the plan added.

## Breakdown

1. **How will a planner change a member from the code under a plan?** By editing it in the desktop
   app's details panel or with the command-line app's `code edit`, changing any of its name, kind,
   description and the details its language has (for a C# member, its parameters and return type).
   Both apps behave the same. **A**
   1. **What does the planner see as the member's parameters and return type while editing it?**
      The member's parameters and return type as the code has them, filled in and ready to change,
      as for a member the plan added. **B** (today those fields are blank for a member from the code)
   2. **What does the member keep when the planner leaves part of it alone?** Everything the
      planner didn't change stays as it is in the code, including its parameters and return type.
      Its name (`DisplayText(string, string)`) and its identity stay the same. **B** (today any edit
      of a member from the code that has parameters drops them: the method becomes `DisplayText()`
      and gets a new identity)
   3. **What does the plan record for the edit?** Only what the planner actually changed. A
      description-only edit records only the new description. **B** (today it also records a new
      name and identity)
   4. **What does the command-line app's `code edit` change when only some options are given?**
      Only what the options given name. A `--detail parameters=…` replaces the parameters; leaving
      it out keeps the member's parameters from the code. **B** (today leaving it out clears them)
   5. **What happens when the member's build unit was read before members from the code kept
      their parameters and return type?** Nothing special: the build unit is refreshed by hand
      before planning on it. A description-only change still works at once (1.2 holds for every
      member); a signature change on a member read before the fix may lose its parameters until
      it's refreshed (OQ4). **A**
2. **How will a planner see which members' callers are affected?** A change to a member's
   signature (its name, kind, parameters or return type) marks every line ending at the member, the
   caller at the start of each, and each use of it in the callers' method flows as modified. A
   change to anything else, such as its description, marks only the member's type. **A** (the rule
   is right and applies to every caller; it's set off today only because the edit wrongly changes
   the name)
3. **How will a planner take back the edit?** With Revert Change on the member, which drops its
   change and anything marked because of it. **A**

## Domain model

| Concept | Status |
|---|---|
| Member | documented |
| Type | documented |
| Plan | documented |
| Plan Change | documented |
| Actual State | documented |
| Method Flow | documented |
| Member Use | documented |
| Link | documented |

**Change a member from the code** (1)
- Relationships: a planner edits a Member that the Actual State has, under the open Plan; the Plan
  records a Plan Change for it, listed under its Type.
- Policies: the Plan Change holds **only** what differs from the Actual State; a Member's
  parameters and return type stay as in the code **unless** the planner changes them. A Member from
  the code offers its parameters and return type for editing **as** a planned Member does.
- Events: **when** the edit is made, the Member is shown with its planned values and its Type is
  shown as modified.

**See affected callers** (2)
- Relationships: a Member's signature change marks the Links ending at it, each Link's source
  Member, and each Member Use of it in other Method Flows.
- Policies: **only** a change to a Member's name, kind, parameters or return type is a signature
  change; a description change is not.

**Take back the edit** (3)
- Relationships: reverting a Member's Plan Change takes back what it marked.

## Domain changes

| Change | Concept | From | Doc updates |
|---|---|---|---|
| Redefines | Member | 1.1, 1.2 | `map/code/member.md` Rules: after "A plan can add, change, rename or remove one, … needing only a name, plus any extra details its language has, …", add: "A member from the code has those details too (for C#, its parameters and return type, as the code has them), so editing it under a plan starts from them, and a detail the planner leaves alone stays as in the code." No change to Related, `README.md` or `ontology.ttl`. |

Plan Change and Member Use are used without a change in meaning: their docs already say a plan
change holds only what differs from the actual state, and that only a signature change marks a
member's callers.

## Non-functional requirements

None.

## Open questions

- **OQ1** (1.1): When a planner opens a member from the code to edit it, should its parameters and
  return type from the code be shown filled in, ready to change, as for a member the plan added?
  - **Answer (2026-12-16):** Yes, fill them in.
- **OQ2** (1): Does the same thing happen when the description is edited in the desktop app?
  (From `symptoms.md`.)
  - **Answer (2026-12-16):** The fix covers both apps; check the desktop app first. Checked with a
    test of the desktop details panel (this session can't drive the desktop window): a
    description-only edit there sends the same edit as the command-line app, which the product
    turns into `DisplayText()`. So yes, the desktop app has the same bug.
- **OQ3** (2): Is every caller of an edited method marked, or only some? (From `symptoms.md`.)
  - **Answer (2026-12-16):** Check in the app first. Checked with the command-line app on the
    MiRead sample: `DisplayText` has two callers, and both `Compose` methods and both lines into
    `DisplayFormatting` are marked modified. Every caller is marked.

- **OQ4** (1.5): Members from the code keep their parameters and return type only once their build
  unit is refreshed. Until then, what happens when a planner changes such a member's parameters or
  return type? (Raised while designing the fix.)
  - **Answer (2026-12-16):** First answered "ask the planner to refresh first", then replaced while
    deciding D2: "Don't build any infrastructure for this. I can just remember to refresh MiRead. No
    one else is using this app yet since we aren't at MVP." So no check and no message: build units
    are refreshed by hand after the fix.

## Completion checks

- [x] C1 every breakdown question has an answer, or an open question that asks for it.
- [x] C2 every domain concept in the breakdown is in the **Domain model**.
- [x] C3 every concept the request adds, renames, redefines or retires is in **Domain changes**, and nothing else is.
- [x] C4 every open question has an answer.
- [x] C5 nothing in the outcome cites or refers to code or parts of the codebase (classes, files, tables, endpoints, services, frameworks). Everything is in domain language.

**Fixed while checking (2026-12-16, design):** added 1.5 and OQ4 with its final answer (no
refresh check), and took out the refresh rule and policy the first answer had added.

**Fixed while checking:** C3: the OQ1 answer means a member from the code now carries its
parameters and return type for planning, so Member is now a redefine in **Domain changes**. C1:
added 1.4 for how `code edit` treats options left out, which the OQ1 answer brings up.
