---
name: mich-review-authorization
description: Review a change set (a pull request, a commit range, or an area of the codebase) against the authorization docs of the components it touches (docs/architecture/components/<component>/authorization.md) — how endpoints and other entry points are secured, how permission checks are made, and how failures are reported — and comment each violation on the pull request if there is one. Use when asked to check a PR, branch, commits, or folder for endpoint security or authorization problems.
---

# Review: Authorization

## User Input

```text
$ARGUMENTS
```

Arguments: `<change set> [--no-post [--out <path>]]` — see
[Arguments](../mich-review-change-set/review-procedure.md#arguments).

Dimension tag for findings and comments: `mich-review-authorization`.

## Governance

- **Rules** — every file matching `docs/architecture/components/*/authorization.md`, found by
  globbing at run time. Each one describes authorization for one component, and applies only to that
  component's code: the source paths named in the `README.md` beside it, minus anything that
  README or the authorization doc says is covered elsewhere. This skill does not know how
  authorization works in the application; everything it checks comes from those docs. If none
  exist, say so and stop — post nothing.
- **Also owned here** — any rule in another doc that
  [Who owns which rule](../mich-review-change-set/review-procedure.md#who-owns-which-rule) assigns to
  `mich-review-authorization` (for example, an architecture rule about which layer authorization
  lives in, or a testing rule that endpoint tests cover the unauthenticated and forbidden cases).
- **Reference** — any docs that an authorization doc links to for background (for example, a domain
  doc describing the permission or role model). Read them to understand the rules; they are not
  rules themselves unless the authorization doc says so.

## Steps

Follow the [shared review procedure](../mich-review-change-set/review-procedure.md) with these
additions.

1. **Resolve and scope** the change set (procedure steps 1–2), and load the docs above (step 3).
   Map every in-scope file to the component whose source paths contain it, and keep only the
   authorization docs for components the change set touches. If changed code that has entry points
   or authorization machinery falls in no component with an authorization doc, don't invent rules
   for it — list it in the summary as not reviewed. In the steps below, "the doc" means the
   authorization doc of the component the code belongs to.
2. **Learn each component's authorization model from its doc** before looking at code. Write down,
   in your own working notes, per component:
   - the kinds of caller and what grants each one access (*Conceptual Model*);
   - the entry points that must be secured (HTTP endpoints, message handlers, jobs, pages, …) and
     how they are recognized in code;
   - the mechanisms the doc names — attributes, decorators, middleware, policies, guards, filters,
     authorizer/permission services, current-user resolution — and the layer each one belongs in;
   - which entry points may be public, and how that must be marked;
   - how a permission check must be made (which service, which call, where in the handler) and how
     the permission and the resource scope are chosen;
   - how failures must surface (status codes, exceptions, response shapes);
   - what tests the doc requires for authorization, and where they live;
   - how each piece of the authorization machinery itself must behave.

   Most of these come from the doc's *Code Architecture* subsections (*Where Authorization Logic
   Lives*, *How the Checks Are Built*, *Where Checks Are Triggered*, *How Failures Are Reported*) and
   its *Testing* section. This is the checklist for the steps below. Do not add rules the doc doesn't
   state.
3. **Find the authorization surface** in the change set, using the types, files, and naming patterns
   from step 2:
   - entry points that are new, or whose route, verb, parameters, or body changed (a change to what
     an entry point *does* can change what it needs to check);
   - any added, removed, or changed use of the authorization mechanisms the doc names;
   - changes to the authorization machinery itself.

   If none of this is touched, say "no authorization surface in this change set" and stop — post
   nothing.
4. **Check every new or changed entry point** against the doc:
   - **Coarse layer**: it carries whatever declarative protection the doc requires (attribute,
     decorator, route guard, policy, …). Public access only for the cases the doc allows, marked the
     way the doc says.
   - **Fine layer**: it makes the permission check the doc requires, in the place and form the doc
     describes, before doing any work — using the sanctioned services, not hand-built substitutes.
   - **Right permission and right scope**: the permission checked matches what the entry point
     actually does (e.g. view vs. edit vs. manage), and the scope matches the resource the request
     actually touches. Trace the ids from the route, query, and body to what is read or written — a
     check against one resource while the work touches another is a finding.
   - **Every resource covered**: an entry point touching several resources checks each of them, or
     uses the set-based approach the doc describes.
   - **Extra rules kept**: any special-case checks the doc describes for particular endpoints (for
     example, impersonation or ownership rules) are still in place when the change touches those
     endpoints.
   - **Failure mapping**: failures surface the way the doc's failure-handling rules describe — no
     custom status codes or response bodies the doc doesn't allow.
5. **Check changes to the authorization machinery itself** against the doc's description of how
   each piece must behave. If the change intentionally changes that behavior, the doc must be
   updated in the same change — a behavior change without a change to that component's
   `authorization.md` is a finding.
6. **Check authorization tests.** For each new or changed entry point and each changed piece of
   machinery, look where the doc says authorization tests live for the cases it requires (typically
   an unauthenticated case and an insufficient-permission case). Missing cases are findings; how
   those tests are written is left to `mich-review-test-coverage`.
7. **Verify, write suggestions, and post or return** (procedure steps 5–7). Suggestions for a missing
   or wrong check should name the exact mechanism, call, and permission the doc prescribes, and point
   at a nearby entry point in the codebase that already does it the right way.
