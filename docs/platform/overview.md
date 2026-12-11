# Platform overview

Which TALXIS repository owns what, and how the parts work together.

<!-- K018 -->
| Used by | For |
| --- | --- |
| [TALXIS CLI](https://github.com/TALXIS/cli) | Workspace validation, component instance scaffolding, language server |
| [Build SDK](https://github.com/TALXIS/sdk) | Build-time validation, packaging checks, solution version stamping |
| [Templates](https://github.com/TALXIS/templates) | Changes to a workspace made by template post-actions. Scaffolding is to move into this repository |

<!-- K059 -->
| Capability | Description |
|---|---|
| Backend services | Separate services that, from the effective metadata and its metadata deltas, provision storage and serve records. With a data API over a small database, the local environment is a complete stand-in for a Dataverse environment in tests |

<!-- K066 -->
## Ownership

Owned by this repository:

| Concern | Nupkg |
|---|---|
| Component types and their component type definitions; the representation of component instances, solutions, solution layers and dependencies | core |
| Effective metadata, its metadata versions and its metadata deltas | core |
| Workspace edits that create and change component instances in memory | core |
| Facts about one runtime, such as Dataverse's component type codes and system attributes | its runtime profile |
| Reading and writing a format, such as a SolutionPackager folder or a solution zip | one per format |
| Loading metadata from a live environment or from solution nupkgs | one per metadata source |
| Validation rules that check metadata | with the component type or nupkg they concern |
| Language features (diagnostics, completions, workspace edits over open documents), without a process | its own |
| Answers to metadata requests in Dataverse's Web API shapes, without a web server | its own |
| Answers to Dataverse's solution messages (import, upgrade, uninstall, export), without a server | its own |
| Description of a workload as a workload contract that any channel can present, without a process | its own |
| Generation of typed code (C#, TypeScript) from the effective metadata | one per language |
| Analyzers that hold this repository and its consumers to the code rules | their own |
| Resolution of user layers over deployed metadata | core |

<!-- K067 -->
Owned elsewhere:

| Concern | Owned by |
|---|---|
| Processes, commands, sign-in, starting a local environment, mapping of templates to workspace edits | command line tool |
| Template content | template pack |
| Build-time validation, packaging, resolution of references to projects and nupkgs | build SDK |
| A local environment: the server, its wire protocols, sign-in, keeping its state | the backend |
| Storage of business data and user layers, the data API, database provisioning, enforcement of security on records | a data service |
| Execution of plug-ins, flows and business rules, for every caller | a logic engine |
| Presentation of a workload: graphical front ends, conversations, servers that agents connect to | the frontend ([TALXIS/base-controls](https://github.com/TALXIS/base-controls)) and the backend ([TALXIS/backend](https://github.com/TALXIS/backend)) |

<!-- K069 -->
## Seams

The kernel meets everything around it at nine seams.

| Seam | Content |
|---|---|
| Library API | Load, query, change, validate, write |
| Language features | The same, driven by documents open in an editor |
| Metadata API | Dataverse's Web API shapes for its metadata entity sets (`EntityDefinitions`, `RelationshipDefinitions`, `GlobalOptionSetDefinitions`) |
| Component instance records | The records of entities whose records are component instances (`systemform`, `savedquery`, `appmodule`, `sitemap` and the like), projected from the effective metadata and served by the data API. A front end that reads other shapes gets an adapter outside this repository |
| Solution messages | Dataverse's messages for the life of a solution, such as import, upgrade, uninstall and export, with their parameters, results and refusals |
| Workload contract | What a caller can do in a workload, in a representation any channel can present: entities and attributes with their requirements, named queries, commands, and the business rules that govern them |
| Change feed | What changed between two metadata versions, in terms a data service turns into database schema changes and a program that caches metadata turns into a refresh of its cache |
| Metadata sources and formats | The C# types that a new format or metadata source implements |
| External references | Component instance identities named by documents outside a solution: tests, scripts, plug-in code, descriptions of the business |

<!-- K105 -->
## 5. Runtime-neutral core

A runtime is what a workload is deployed to and does not modify: the code a platform provides to run the workload. A
workload is the metadata and code in its own repository. Dataverse with its own UI is one runtime. The backend,
[TALXIS/backend](https://github.com/TALXIS/backend), and the frontend,
[TALXIS/base-controls](https://github.com/TALXIS/base-controls), are together another.

<!-- K370 -->
Together with the metadata API, these messages are what a local stand-in for an environment needs from the kernel: a
process that takes a solution the way an environment does and reports the resulting metadata. A data API over a
database provisioned from the change feed completes the local stand-in for tests. The process, its wire protocols,
sign-in and the database belong to the backend, outside this repository.

<!-- K373 -->
A server that agents connect to, the data API and the code that enforces the business rules belong to the backend. They
read the same workload contract, so a business rule cannot hold on one channel and not on another.

<!-- K622 -->
- an editor extension, in its own repository, that starts the language server when it finds a solution manifest

<!-- K671 -->
## Related repositories

| Repository | Role | Meets this repository at |
|---|---|---|
| [TALXIS/cli](https://github.com/TALXIS/cli) | commands, the language server process, starting the local environment | the library API and the API packages |
| [TALXIS/sdk](https://github.com/TALXIS/sdk) | MSBuild SDK: validation, packaging, resolving references | the library API; supplies the resolved graph of solutions |
| [TALXIS/templates](https://github.com/TALXIS/templates) | templates, until scaffolding moves into this repository | workspace edits, through the command line |
| [TALXIS/backend](https://github.com/TALXIS/backend) | the local and self-hosted environment: wire protocols, the data service, storage | the API packages, the change feed, the query library |
| [TALXIS/base-controls](https://github.com/TALXIS/base-controls) | the frontend: the shell, the pages (form, view, dashboard, control page) and the controls that render a workload from its metadata | the metadata API, through a back end; the workload contract |
| [TALXIS/agentbox](https://github.com/TALXIS/agentbox) | the container agents run in | ships the tools and their offline caches |
| [TALXIS/lab](https://github.com/TALXIS/lab) | the end-to-end demonstration | its checkpoints are where the exit criteria of the milestones are shown to hold together |

<!-- B014 -->
The frontend, which renders the user interface from what this backend serves, is
[TALXIS/base-controls](https://github.com/TALXIS/base-controls), to be renamed `frontend`. Together the backend and the
frontend are the TALXIS runtime.

<!-- B033 -->
The frontend is a third repository with a direction of its own, in
[TALXIS/base-controls](https://github.com/TALXIS/base-controls). Where the backend and the frontend meet is described
in [frontend-requests.md](https://github.com/TALXIS/backend/blob/master/docs/design/hosting/frontend-requests.md).

<!-- B034 -->
A runtime is what a workload is deployed to and does not modify: the code a platform provides to run it.

| Concern | Owned by |
|---|---|
| <!-- B040 --> The process: start, stop, configuration, health | backend |
| <!-- B041 --> Wire protocols: Dataverse's Web API and its SOAP organization service | backend, one nupkg per protocol |
| An in-process protocol binding of the same messages, for tests | backend |
| The message pipeline: one path for every request, with the pipeline stages where security and logic apply | backend |
| The data service: queries and changes against a database, in Dataverse's shapes | backend |
| Provisioning and changing a database from the kernel's change feed | backend |
| Storage engines: SQLite, SQL Server, PostgreSQL | backend, one storage package per engine |
| Security on data: who may read and change what | backend |
| <!-- B042 --> Sign-in: accepting a token and knowing who is calling | backend |
| <!-- B043 --> Keeping an environment: its solution state, its database, environment snapshots and reset | backend |
| <!-- B044 --> Storing user layers and other data that belongs to a person | backend |
| <!-- B045 --> Running registered logic in the pipeline | backend, its own nupkg |
| <!-- B046 --> A server through which agents use a workload | backend, its own nupkg |
| <!-- B047 --> What solutions mean, solution layers, effective metadata, dependencies, solution operations | the kernel |
| The shapes of the metadata API and of solution messages, and their answers | the kernel's API packages |
| Parsing FetchXML and OData queries into one query model | the kernel repository's query library |
| Commands that start a local environment and deploy to it | the command line tool |
| Shipping the backend in the container that agents use | the agent container |
| Rendering: shell, pages, controls | the frontend, [TALXIS/base-controls](https://github.com/TALXIS/base-controls) |

<!-- F006 -->
The frontend is one of three repositories. Where the frontend overlaps with one of the other two, the other one takes
precedence.

<!-- F007 -->
| Repository | Location | Subject |
|---|---|---|
| Kernel | [TALXIS/metadata](https://github.com/TALXIS/metadata) | What solutions mean: component instances, solution layers, effective metadata, validation |
| Backend | [TALXIS/backend](https://github.com/TALXIS/backend) | The data API and the metadata API over the wire, compatible with the reference platform |
| Frontend | this repository | Rendering a workload from its metadata, and the UI components for what the metadata cannot express |

<!-- F008 -->
The backend and the frontend together are the TALXIS runtime: what a workload is deployed to and does not modify, the
code a platform provides to run the workload. A workload is the metadata and, where needed, the code in its own
repository. A workload reaches the TALXIS runtime through declarations and the levels of extension, and changes nothing
in the runtime.

<!-- F009 -->
These documents use the word runtime for nothing smaller. The object that holds the state and the lifecycle of one
control is its controller.

<!-- F048 F049 F050 F051 F052 F053 F054 F055 -->
| Concern | Owned by |
|---|---|
| Field controls, the form composite, grids and other dataset controls, the command bar | frontend |
| Pages: form page, view page, dialog, dashboard, control page | frontend |
| Shell: layout, navigation from the sitemap, switching between app modules, notifications, panels | frontend |
| Host services: the context of the code component contract and the client API over a back end, loading of controls and scripts, routing | frontend |
| The look: tokens, themes, density, layouts | frontend |
| Data access in the browser: records, datasets, data providers, building FetchXML, formatting | frontend |
| Reading metadata in the browser, through one metadata provider interface | frontend |
| Guardrails for code that extends the frontend: public API, lint rules, guidance for agents | frontend |
| The TALXIS host: shell, pages and host services assembled into one static website | frontend |
| Forms, views, sitemaps, app modules, commands and themes as component instances; their validation, layering and merge | kernel |
| Declared rules that hold for every caller, and the workload contract | kernel declares, back end enforces |
| The data API, the metadata API over the wire, security, sign-in, files | back end: the reference platform or the backend |
| One deployment of a host: its addresses, identity provider and tenant settings | the workload that deploys it |
| Scaffolding, command line, design and prototype tools | their own repositories |
| Acceptance test step bindings | [TALXIS/testkit](https://github.com/TALXIS/testkit) |

<!-- F452 -->
## Related repositories

| Repository | Relation |
|---|---|
| [TALXIS/metadata](https://github.com/TALXIS/metadata) | Declares what the frontend renders; validates it; serves it as effective metadata |
| [TALXIS/backend](https://github.com/TALXIS/backend) | The back end of a local host: data API, metadata API, change feed |
| [TALXIS/testkit](https://github.com/TALXIS/testkit) | Acceptance scenarios that run against every host |
| [TALXIS/lab](https://github.com/TALXIS/lab) | The end-to-end demonstration. Its checkpoints are where the exit criteria above are shown to hold together with the other repositories |
