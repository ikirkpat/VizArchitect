# Architecture Docs Format

How to add entries to the three system-wide architecture docs in `docs/architecture/`:
`services.md`, `service-level-diagram.md`, and `external-dependencies.md`. These start out with
their headings and intro text in place and every table, list, and diagram empty. Each skill or
prompt that documents part of the system adds its entries here, in the forms below.

General rules for all three:

- **Add, don't rewrite.** Add the entries for what you're documenting, and correct an existing
  entry only where the code contradicts it. Leave other entries alone.
- **Keep the static text.** Don't change headings, intro text, table headers, or the **Caveats
  baked into this diagram:** labels. The one exception is the dashed-arrow note in the
  service-level diagram's intro (see [Intro](#intro)).
- **Match the existing entries.** Once a doc has entries, follow their naming and style. The
  examples below are from another project; use them for form, never for content.
- **One short phrase per table cell**, with file paths, identifiers, and configuration keys in
  backticks.
- **Only state what you verified.** If you can't determine a cell, write `TBD` and a short note on
  what's missing and where it would be found.

## `services.md`

Every deployable or independently-run project in the repo goes in exactly one of the four
tables. Use the same service name here as in the diagram and the component docs.

### Deployed Services

Anything the project's deployment or pipeline definitions ship and run: web APIs, frontends,
workers, functions, scheduled jobs, migration runners. A service is typically an executable in
the project, such as a web project or a console application.

| Column | What goes in it |
|---|---|
| Service | The service name, in bold. |
| Purpose | What the service is for, in one phrase. |
| Tech Stack | Its primary framework and version, plus key libraries where they define it. |
| Source | Its startup project's path, in backticks. |
| Deployment | What it's deployed on and how it runs (a long-lived service, a static build, a function, an on-demand task, a pipeline step), with the deployment definition's path in backticks. |

```markdown
| **Core Backend** | Serve the application logic for the app | ASP.NET Core 10 Web API | `src/Backend/Core` | Docker image on ECS as a long-lived service (`devops/Deployment/CoreBackend`) |
| **Frontend** | Serve the UI for the app | React, Vite, TanStack Router/Query, npm | `src/Frontend` | Static build artifact (`devops/Deployment/Frontend`) |
| **DbMigrations** | Applies EF Core migrations | .NET / EF Core tooling | `devops/storage/DbMigrations` | Run as a pipeline step, not a standing service |
```

### Manually-Run CLI Tools

Executables a person runs by hand that aren't wired into CI/CD, such as data extracts, one-off
reconciliation jobs, or admin scripts. Treat them as first-class participants when reasoning
about data flow or access: they often run against real environments with real credentials.

| Column | What goes in it |
|---|---|
| Tool | The tool name, in bold. |
| Purpose | What it does, in one phrase. |
| Tech Stack | Its primary framework, plus the command-line library if it uses one. |
| Source | Its startup project's path, in backticks. |

```markdown
| **Extracts** | Pulls anonymized data for a research study and uploads it to object storage | .NET console app (`CommandLineParser`) | `src/App.Extracts` |
| **IdLookup** | Reconciles identifiers between two systems, recording snapshots for auditability/rollback | .NET console app | `src/App.IdLookup` |
```

### Dev/CI-Only Tooling

Projects that are never deployed and exist only to support local development or CI, such as
readiness checks, database seeding, and test suites.

| Column | What goes in it |
|---|---|
| Project | The project name (not bold). |
| Purpose | What it does. If CI runs it, name the pipeline file that runs it, in backticks. |
| Source | The project's path, in backticks. |

```markdown
| WaitForStorage | Blocks until SQL Server is accepting connections before migrations/seeding run | `devops/storage/WaitForStorage` |
| Seeding | Seeds/resets the local or E2E database | `devops/storage/Seeding` |
| EndToEndTests | Cypress end-to-end test suite for the frontend; the suite CI runs (`devops/Testing/buildspec-end-to-end-tests.yml`) | `src/App/EndToEndTests` |
```

### Shared Libraries

Projects referenced by project reference from the services above and not independently
deployed. Also include external packages the services share (for example, from a private NuGet
feed), and note that they live outside this repo.

| Column | What goes in it |
|---|---|
| Library | The library or package name, in backticks; add "(external repo)" for one outside this repo. |
| Purpose | What it provides, in one phrase. |
| Referenced By | Every project that references it, by short name. When you document a service that uses a library already listed, add the service here. |

```markdown
| `App.Business` | Core domain/business logic | Data, Api.Core, Extracts |
| `App.Data` | EF Core `DbContext`(s) and repositories | Api.Core, Extracts, IdLookup |
| `App.Data.Integration.Ports` | Interfaces/abstractions for an external-system integration boundary | Adapters.Real, Adapters.Mocked |
| `Company.Shared.*` (external repo) | Generic framework shared across apps, consumed as NuGet packages from a private feed, not this repo | App.Data, Worker |
```

## `service-level-diagram.md`

Two mermaid diagrams (internal, then external) and a table of every arrow in both. Every service,
CLI tool, and data store in `services.md` and `external-dependencies.md` should appear in them.

### Intro

The intro says "Dashed arrows are non-HTTP or lower-frequency relationships." When you draw a
dashed arrow of a kind the intro doesn't name yet, add the kind in parentheses at the end of that
sentence, or to the list already there: e.g. "Dashed arrows are non-HTTP or lower-frequency
relationships (browser-direct storage downloads, SSO trust, telemetry export, on-demand
invocation)."

### Internal Services & Data Stores

Inside the `flowchart TB` block, group the internal nodes into one subgraph per kind, creating
each subgraph the first time it's needed:

| Subgraph | Holds |
|---|---|
| `subgraph Clients["Clients"]` | Frontends |
| `subgraph Backend["Backend Services"]` | Backend services, workers, functions, jobs |
| `subgraph ManualTools["Manually-Run CLI Tools"]` | Manually-run CLI tools |
| `subgraph Stores["Data Stores"]` | Databases, caches, object storage, queues |

Give each node a short ID, a label without bold, and a second line (after `\n`) naming its
technology or role. Use `[("...")]` for databases and caches. Then draw one arrow per
relationship, labeled with the mechanism where it isn't obvious: `-->` for regular synchronous
relationships and `-.->` for non-HTTP or lower-frequency ones. Include every connection from a
service or tool to a data store. Put the arrows after all the subgraphs.

```mermaid
flowchart TB
    subgraph Clients["Clients"]
        WebApp["Frontend\n(React SPA)"]
    end

    subgraph Backend["Backend Services"]
        CoreApi["Core API\n(ASP.NET Core)"]
        Worker["Background Worker\n(ECS Fargate task)"]
    end

    subgraph ManualTools["Manually-Run CLI Tools"]
        Extracts["Extracts\n(data export)"]
    end

    subgraph Stores["Data Stores"]
        AppDB[("App SQL Server")]
        Redis[("Redis")]
        S3[("S3 / Object Storage")]
    end

    WebApp -->|"REST/HTTP"| CoreApi
    CoreApi -.->|"invoke on demand"| Worker
    CoreApi --> AppDB
    CoreApi --> Redis
    WebApp -.->|"download via time-limited URL"| S3
    Extracts --> AppDB
```

### External System Integrations

Inside the `flowchart LR` block, put one platform subgraph named for the system (e.g.
`subgraph App["App Platform"]`), created the first time it's needed. In it, repeat each internal
service, worker, or CLI tool that talks to something external, one node each with a short label,
reusing its name from the first diagram so the two read as one system. Leave out internal nodes
with no external connections.

Outside the subgraph, draw one node per external system in `external-dependencies.md`, with a
short ID and a label giving the system's name and, on a second line (after `\n`), what the
project uses it for. Then draw one arrow per relationship, labeled with the mechanism where it
isn't obvious: `-->` for regular calls and `-.->` for trust relationships, telemetry, and other
lower-frequency ones. For inbound relationships such as SSO, point the arrow from the external
system to the internal node.

```mermaid
flowchart LR
    subgraph App["App Platform"]
        CoreApi2["Core API"]
        Worker2["Background Worker"]
        Extracts2["Extracts"]
    end

    Sis["Student Information System\ncurrent SIS integration"]
    Sso["Identity Provider\n(SSO)"]
    Observability["Observability Stack\n(Prometheus/Tempo/Grafana)"]
    ErrorTracker["Sentry\n(error tracking)"]

    CoreApi2 --> Sis
    Worker2 --> Sis
    Sso -.->|"SSO trust"| CoreApi2
    CoreApi2 -.->|"OTLP traces/metrics"| Observability
    CoreApi2 -.-> ErrorTracker
```

### Caveats

Under each diagram's **Caveats baked into this diagram:** label, add one bullet per non-obvious
fact a reader needs to interpret that diagram correctly. Link [Open Questions](open-questions.md)
where a caveat is an unresolved question rather than a fact.

- **Internal diagram** — places where the diagram simplifies reality: behavior that differs
  between local and deployed environments, disabled or unused infrastructure that appears in
  configuration, databases that look shared but aren't, and manual tools with no CI/CD path.
- **External diagram** — integrations that are mocked or swapped out in some environments,
  legacy systems being migrated away from or kept only as a rollback point, and integrations
  used by only one tool.

```markdown
- The Worker is started by an AWS ECS `RunTask` call in every real environment; local dev substitutes a child-process spawn.
- "App SQL Server" and "Admin SQL Server" are two physically separate databases, not two schemas in one database.
- Locally and in the E2E environment, the real SIS integration is swapped for an in-process mocked adapter, so no network call happens there.
```

### Relationship Reference

One row per arrow in either diagram, in the same order as the diagrams. From and To use the
diagram labels, and can list several nodes when they share a relationship. Mechanism is the
protocol or API used. Notes holds what a reader needs to find the code or configuration, such as
an environment variable, an endpoint path, or the library used.

```markdown
| Frontend | Core API | REST/HTTP | `VITE_SERVER_HOST` |
| Core API | Background Worker | AWS Lambda invoke | On-demand path, in addition to the regular CloudWatch schedule |
| Core API, Background Worker, Extracts | App SQL Server | EF Core / ADO.NET | Same physical database for all three |
| Core API | Student Information System | HTTPS via SDK | Mocked in-process for Local/E2E |
| Identity Provider | Core API | Inbound SSO trust | Services trust the IdP rather than calling out per request |
```

## `external-dependencies.md`

One `###` section per item, each a short paragraph. Name every service and tool that uses it, and
add to that list when you document another service that does.

### Data Stores

Databases, caches, object/file storage, and queues the services read from or write to. Head each
section with the store's name and, in parentheses and backticks, the database or resource name
where there is one. Say what it holds, what backs it in production and what replaces it locally
or in test environments, the configuration keys that point to it, and every service and tool
that uses it. Call out stores that look shared but aren't, such as two databases on separate
hosts migrated by the same tool.

```markdown
### App SQL Server (`AppDB`)
The primary application database. Holds `AppContext` entities (users, orders, products, etc.).
Shared by Core API, Background Worker, and the Extracts CLI tool.

### Redis
ElastiCache in production; a local `redis` container via `devops/docker-compose-storage.yml`.
Used by Core API and Background Worker for caching (`Cache:Redis:Configuration`).

### S3 / Object Storage
AWS S3 in production/staging (`AWSConfig:S3BucketName`). Locally, setting
`AWSConfig:LocalFileServerDomain` swaps S3 for a directory on disk served by a local file-server
container. Used for file uploads; downloads go straight from storage to the browser through a
time-limited URL issued by Core API.
```

### External Systems

Third-party and organization-internal APIs, identity providers, observability and
error-tracking services, and cloud control planes the services call. Head each section with the
system's name and, after an em dash, its role where that helps (e.g. "— current SIS
integration"). Say what it provides, who maintains it, how it's reached (SDK or package,
endpoint, configuration keys), every service and tool that uses it, and whether the relationship
is an outbound call or inbound trust (e.g. SSO). Note where it's mocked or swapped out in some
environments, legacy systems kept only for migration or rollback, and configured integrations
that aren't actually live, linking [Open Questions](open-questions.md) where relevant.

```markdown
### Student Information System — current SIS integration
An API Gateway-fronted service maintained outside this repo, accessed via the `Sis.SDK` NuGet
package. Consumed by Core API and Background Worker. Locally and in the `E2E` environment this is
swapped for an in-process mocked adapter (`SisClient:UseMock=true`), so no network call happens
there.

### Identity Provider
External SSO/identity provider (WS-Federation: `WTRealm`, `ValidAudience`). Core API trusts it as
its identity provider — this is inbound trust, not an outbound call per request.

### Sentry
Error tracking for Core API and Background Worker, configured via a DSN in each service's app
config.
```
