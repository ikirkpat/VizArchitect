# VizArchitect — User Journeys

Step-by-step walkthroughs of how people would use VizArchitect v1, built only from the decisions in
[discovery/general.md](discovery/general.md). Each step cites the decision it relies on. Where a journey needed
something discovery hadn't decided, the step is marked **GAP** and listed at the end. All gaps are
now answered; see **Gap answers**, and **Decisions so far** in discovery.

The point is to test whether the decisions fit together in real use. These are not designs: they
describe what the user does and sees, not how the product is built.

_Drafted 2026-11-24. J1 and J5 updated the same day for the reworked map building (U1 to U7 in
discovery)._

## People

- **Developer (planner)**: any developer on the team (Q43). Plans their own changes.
- **Reviewer**: another developer or lead who looks at a plan and decides whether to approve it,
  outside the product (Q1).

## J1. Set up a system for an existing codebase

Dana's team has a .NET codebase. Dana wants a map of it.

1. Dana installs the VizArchitect desktop app (Q44).
2. Dana creates a new system folder, picking where it goes (G1).
3. Dana tells VizArchitect where the code is on their machine (Q24).
4. Dana creates the components by hand, one for each thing the team deploys (U1).
5. On each component, Dana presses "add from entry point", picks the component's top-level
   `.csproj`, and chooses the .NET adapter. The adapter follows the project's references and adds
   every build unit it depends on. A build unit another component already added is reused, not
   read again (U7).
6. The adapter reads each build unit's code and fills in its contents. VizArchitect saves the
   actual state in the folder (Q18). How long this may take has no target yet (G2).
7. Dependencies between build units are found automatically (U4). A shared library referenced by
   two components shows up outside them as a module (U5).
8. Dana commits the folder to the repo. Sharing is outside the product (Q13).

## J2. Explore the existing system

Sam joins the team and wants to understand the system.

1. Sam pulls the repo and opens the system folder in the desktop app (Q13, Q44).
2. Sam sets where the code is on their machine (Q24). This is optional for viewing (Q22).
3. Sam sees the System level, with components and the abstract systems they talk to (Q29).
4. Sam drills into a component, then a build unit, then a folder (Q10). **GAP G3**: how
   navigation works (zooming smoothly vs. clicking to drill in), and whether Sam can **search**
   for a class by name instead of drilling down to it.
5. Sam switches from the folder grouping to the namespace grouping (Q6).
6. Sam turns off "uses in signatures" lines, because there are too many (Q42).
7. Between two components, Sam sees one rolled-up line with a count, and opens its breakdown (Q42).
8. Sam opens a class and jumps to its source, because the code is on Sam's machine (Q22).

## J3. Plan a change

Dana needs to add payment support: a new API endpoint, a new service class, and a call to an
outside payment provider.

1. Dana opens the folder and refreshes the actual state, so Dana plans against current code (Q21).
2. Dana creates a new plan. **GAP G4**: what a plan has besides its changes (a title? a
   description? an author?).
3. Dana adds an abstract system, "Payment Provider", with an integration point using the team's
   HTTP API pattern (Q29, Q27, Q41).
4. Inside an existing component, Dana adds a planned class `PaymentService` in a folder, with two
   planned methods (Q40, Q41). **GAP G5**: how much detail a planned item needs. A name only, or
   also things like a method's parameters and return type? The build spec has to be detailed enough
   to build from (Q2).
5. Dana draws planned dependencies: the existing `OrderController` will call `PaymentService`, and
   `PaymentService` will call the Payment Provider's integration point (Q41).
6. Dana adds a planned integration point on the API component for the new endpoint (Q45).
7. Dana renames an existing class as part of the plan. **GAP G6**: whether a rename or a move is
   its own kind of plan change, or a remove plus an add. This matters for marking changes "built"
   later (Contradiction B).
8. Planned items look clearly different from existing ones (our reading in **Planning and
   approval**).
9. Dana commits the folder with the plan in it.

## J4. Review a plan

Lee is asked to review Dana's plan.

1. Lee pulls the branch and opens the folder in the desktop app (Q13, Q14). The code is optional
   (Q22).
2. Lee chooses Dana's plan from the plans in the folder (Q18, Q26). **GAP G7**: whether Lee can
   see a **list** of everything the plan changes, or can only find changes by exploring the map.
3. Lee sees when the actual state was last refreshed. **GAP G8**: this is only a suggestion in
   **Risks**. It isn't decided.
4. Lee explores the changes at each level, and the existing parts around them.
5. Lee gives feedback in the pull request. There are no in-product comments in v1 (Q15).
6. Approval happens in the pull request (Q1).

## J5. Build the plan and close it out

The plan is approved.

1. Dana exports the plan as a build spec, a structured file (Q2, Q39), and gives it to an AI agent
   or a developer.
2. The code gets written.
3. Dana refreshes the actual state (Q21).
4. Plan changes that now match the code are marked "built" (Contradiction B). One change
   doesn't match, because the method got a different name, so it's flagged (Q23).
5. One build unit's project file was moved, so it's flagged "code not found" and kept with its
   last-known contents. Dana fixes its path (U6).
6. Dana deletes the plan (Q4) and commits the folder.
7. **GAP G9**: In the meantime, Sam also refreshed and committed on another branch. Both branches
   changed the stored actual state, so git shows a **merge conflict** in the folder. Because speed
   wins over readability (Q19), that conflict may be very hard to resolve by hand.

## J6. Describe another team's system

Dana's system now calls the Shipping system, which another team owns and maps in its own folder.

1. Dana adds an abstract system, "Shipping" (Q29).
2. Dana imports the Shipping team's integration patterns from their folder, so the fields match
   (Q33).
3. Dana adds Shipping's integration points to the abstract system, with the names and fields
   from the pattern (Q27, Q34).
4. Shipping's folder is never linked or updated (Q32). Keeping Dana's description of Shipping
   current is up to Dana's team (see **Risks** in discovery).

## Gaps found

| # | Gap | From | Why it matters | Status |
|---|---|---|---|---|
| G1 | How is a new system folder created: where does it go, and how is the adapter chosen (picked by the user, or detected from the code)? | J1 | It's the very first thing every user does | Answered (see **Gap answers**) |
| G2 | How long may the first read, and later refreshes, of a large codebase take? | J1 | A slow first run loses new users; refresh is manual partly to keep opening fast (Q21) | Answered (see **Gap answers**) |
| G3 | How does navigation work: smooth zoom or click to drill in? Can you search for an item by name? | J2 | On a large codebase, drilling down level by level to find one class is slow | Answered (see **Gap answers**) |
| G4 | What does a plan have besides its changes: a title, a description, an author, a date? | J3 | Reviewers need to know what a plan is for, not just what it changes | Answered (see **Gap answers**) |
| G5 | How much detail does a planned item need, e.g. method parameters and return types? | J3 | The build spec has to be detailed enough to build from (Q2) | Answered (see **Gap answers**) |
| G6 | Is a rename or move its own kind of plan change, or a remove plus an add? | J3 | Matching built code to the plan (Contradiction B) depends on it | Answered (see **Gap answers**) |
| G7 | Can a reviewer see a list of everything a plan changes, not only the map? | J4 | Without one, a reviewer can miss a change hidden deep in the map | Answered (see **Gap answers**) |
| G8 | Is "when the actual state was last refreshed" shown to the user? | J4 | It's the cheap fix for reviewing against a stale snapshot (see **Risks**) | Answered (see **Gap answers**) |
| G9 | When two branches both refresh or change the folder, how are git merge conflicts handled? | J5 | Teams share the folder through git, and the files favor speed over readability (Q19) | Answered (see **Gap answers**) |

## Gap answers

- **G9: Git merge conflicts in a system folder are the team's problem, not VizArchitect's.** The
  product doesn't detect or help resolve them. Teams avoid them by their own conventions (for
  example, only one person refreshes).
- **G5: A planned item needs only a name. Everything else is optional.** The user can add more,
  such as parameters, a return type, or a description, when it helps. The language adapter says
  which extra details its language has (Q9).
- **G6: Rename and move are their own kinds of plan change**, alongside add, change, and remove.
  The reviewer sees "OrderService renamed to OrdersService", the item's dependencies carry over,
  and it's easier to mark as "built" after a refresh (Contradiction B).
- **G1: The user picks where a new system folder goes and where the code is. VizArchitect detects
  which adapters fit the code** (for example, it finds .NET projects), and the user confirms.
- **G2: No speed target yet.** Measure how long the first version takes to read a large codebase,
  then decide.
- **G3: Navigation.**
  - **Double-click** an item to drill down into it.
  - **Scroll** to zoom. Zooming only changes the size of the view, not what's shown. It never
    switches levels.
  - **Click and drag** to pan around the canvas.
  - **Breadcrumbs** to go back up.
  - **Search box**: picking a result jumps to the level that **contains** the item, with the item
    highlighted, so the user sees it in context.
- **G4: Besides its changes, a plan has a title, a description, created and updated dates, and
  free-form links to related artifacts** (for example, a ticket, a design doc, or a pull request).
  No author.
- **G7: A plan has a clickable list of all its changes** (added, changed, removed, renamed,
  moved), grouped by level. Clicking a change jumps to it on the map, the same way search does
  (G3).
- **G8: The date and time of the last refresh is always visible**, for example in the status bar.
