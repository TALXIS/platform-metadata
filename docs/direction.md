# Direction

This document states the purpose of the repository, what it owns, its principles and the review checklist for a
change. It describes the intended design. Where the code stands is in [conformance.md](conformance.md) and
[gaps.md](gaps.md); work in progress is in the issue tracker.

It takes precedence over an issue, a pull request description or another document. An error in it is corrected in a
pull request of its own.

| Document | Subject |
|---|---|
| [architecture.md](architecture.md) | Structure of the kernel |
| [effective-metadata.md](effective-metadata.md) | Solution layers, effective metadata, dependencies, changes to the effective metadata, process hosts |
| [code-rules.md](code-rules.md) | Code rules and the checks that enforce them |
| [roadmap.md](roadmap.md) | Milestones in order |
| [conformance.md](conformance.md) | Dataverse behavior, row by row, and where the code stands on each |
| [gaps.md](gaps.md) | What the design asks for and the code does not do |
| [glossary.md](glossary.md) | The terms of these documents, one meaning each |

The terms in these documents have the meanings given in [glossary.md](glossary.md).

## Purpose

The repository implements the solution framework as a library: what component types and their component instances
mean, how solutions layer and depend on each other, and how solution metadata adds configured component types. The
library needs no environment. The solution framework is that of Microsoft Dataverse, which the design follows and
whose behavior is the specification ([principle 2](#2-dataverse-behavior)).

Measure of success: given a workspace, the kernel reports what the whole workload amounts to, what is wrong with it
and what a change would do, within one second and without a network.

## Rationale

Component instances, of component types such as entities, attributes, forms, views, app modules, security roles and
plug-in registrations, describe a business workload in far less code than writing it by hand. A component instance is a
few declarative facts: the runtime supplies the behavior, tools check the facts without running anything, and every
tool reads them the same way. Hand-written code has to be understood, secured, upgraded and kept working line by line;
a coding agent that works in component instances produces less of it, and a machine can verify the result. This
repository exists to make working in component instances the fastest and the best-checked route.

By default only an environment fully understands a solution, so incorrect metadata is found only when the solution is
imported. Developers and agents need that verification where the edit happens; other back-end platforms provide it as a
local stack or an emulator. An open, shared implementation of the solution framework keeps builds, command lines, front
ends and runtimes in agreement, independent of one tool, file layout or runtime, and keeps solutions usable wherever a
compatible runtime exists.

## Design overview

| Side | What |
|---|---|
| Metadata sources | Solution projects, solution nupkgs, a live environment, other formats, edits made in memory |
| Kernel (this repository) | Component types defined as data; solutions with their solution layers and dependencies; the effective metadata, one metadata version at a time; the metadata delta between two metadata versions |
| Consumers | Validation rules and their diagnostics, the language server, the metadata API in the shapes of Dataverse's Web API, the workload contract, writers for any format, the backend, builds and tools |

The kernel produces the effective metadata: what the solutions in a workspace amount to once layered, as an
environment would see them. Metadata sources feed the kernel; consumers read the effective metadata. Every change
yields a new metadata version and a metadata delta that describes what changed. The kernel keeps the content of each
solution beside the effective metadata, so that a change is written back to the solution it belongs to.

### Capabilities

Each capability is usable without the others.

| Capability | Description |
|---|---|
| Whole workload from source files | A workspace with the solutions being built and every solution they depend on, read, checked and changed without an environment |
| Feedback on edit | Within one second of a file change, a language server tells an editor or an agent what is wrong. The language server also offers the kernel's workspace edits |
| Metadata API | The REST API Dataverse exposes for metadata, answered by the kernel from source files, a live environment or both. The code that answers it is small enough to compile to WebAssembly for a browser or the edge, and can otherwise be used as small separate libraries |
| Local environment | A process that imports solutions and PD packages through the same messages as a Dataverse environment, then answers the same metadata API. A deployment is rehearsed and tests run against it on one machine in seconds. The kernel supplies everything about solutions and metadata |
| Backend services | Separate services that, from the effective metadata and its metadata deltas, provision storage and serve records. With a data API over a small database, the local environment is a complete stand-in for a Dataverse environment in tests |
| Workload on every channel | One workload for a graphical front end, a conversation, an API and an agent. Its business rules are declared once and hold for every caller |
| Deployed metadata and user layers | The runtime enforces the deployed metadata for every user. Where the deployed metadata allows it, users adjust forms, views, navigation and commands in user layers they can reset and switch, without changing the workload for other users |
| Existing workloads | A workload loads into a workspace from its repository, or from a live environment if it was never kept in source control, the same way. An agent then explains the workload's behavior, finds what a change affects and proposes a fix, with no environment provisioned |
| State comparison | Any two states of a workload (working tree, commit, solution nupkg, environment) compared by component instance. Only the difference is delivered to an environment |
| Typed code | C# and TypeScript types generated from the effective metadata, so that a compiler checks imperative code (plug-ins, scripts, controls, tests) against the effective metadata, without an environment |
| Open meta model | Concepts the built-in component types lack, such as declarative business rules, and formats other than the SolutionPackager folder layout |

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

A library for a neighboring concern, such as data packages or FetchXML, may live in this repository as long as the
kernel does not depend on the library and the library can move out without a change to the kernel.

### Seams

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

- DO extend a seam when a change needs something across it
- DO NOT work around a seam

## Principles

### 1. Metadata and formats

The metadata holds identity, names, labels, attribute types and references between component instances. A file layout
is a serialization of the metadata. The SolutionPackager folder is one such format; others are expected.

- DO keep everything that other component instances and tools rely on in the metadata, not only in a file
- DO make every format package able to write a component instance from the metadata alone, without the document it
  was read from
- DO NOT expose the original document outside the format package. It may be kept there to preserve the bytes of
  unchanged content
- DO NOT implement a feature by patching XML, read a file where the loaded metadata has the data, or support reading
  the component instances of a component type without supporting their creation

Test: read a solution, discard the original documents, write, read again. The two workspaces are equal. A metadata
source that never had files, such as a live environment, produces the same workspace.

### 2. Dataverse behavior

Dataverse's behavior is the specification for layering, merging, dependencies, import, upgrade and uninstall.

- DO load any solution that Dataverse's own tools produced
- DO write an unchanged solution back byte for byte; after a change, touch only the files the change requires
- DO base the kernel's behavior on evidence: Dataverse's documentation, or a fixture recorded from a Dataverse
  environment through its public API
- DO state a behavior that has neither as observed or assumed ([conformance.md](conformance.md)), build on it, and
  replace the assumption with a fixture. A behavior that is not written down is invented a second time
- DO mark a rule of the kernel that is not Dataverse's as the kernel's own
- DO use the names of Dataverse's SDK and Web API
- DO go beyond Dataverse by addition only. A solution that uses an addition still imports into Dataverse and behaves
  there as Dataverse treats it
- DO NOT design kernel rules for what Dataverse defines, or contradict Dataverse for input it accepts
- DO NOT force a change to a solution's source files by an update of these libraries
- DO NOT approximate layering, present a precedence rule of the kernel as Dataverse's, or add diff noise to a
  solution's repository

Byte-for-byte fidelity constrains the SolutionPackager format package. It is neither the goal of the repository nor
the acceptance test for a feature of the kernel.

### 3. Whole-workload workspace

A solution is meaningful only with what it builds on: the runtime's own solutions, other vendors' solutions and the
other solutions of the same workload.

- DO bring every solution that a solution depends on into the workspace, through a declared project reference or a
  reference to a solution nupkg, in the solution layers below the solutions that depend on it
- DO treat a solution that the workspace depends on but does not build as read-only
- DO distinguish "does not exist" from "not in the loaded metadata"
- DO NOT certify a workload as sound from partial metadata, or report a component instance as missing because the
  solution that holds it was not loaded
- DO NOT hard-code a list of system entities or attributes
- DO NOT leave the choice of solutions and the order of their solution layers to each consumer. A test may state them
  explicitly
- DO NOT pass an integrity check because nothing was loaded to check against

Test: a solution that extends an entity from another vendor's solution nupkg and a system entity validates offline,
with every reference resolved.

### 4. Pluggable metadata sources and formats

- DO keep the kernel unaware of where metadata came from: a folder, a solution zip, a solution nupkg, a live
  environment, a metadata snapshot or an edit made in memory
- DO write readers and writers against a file set abstraction with an in-memory implementation, so that the same code
  serves a command line, a test, an editor and a browser
- DO treat a live environment as a complete metadata source: a workload never kept in source control loads from its
  environment into a workspace the same way and is written out in any format
- DO NOT use file paths or file access in the core package
- DO NOT reach for the network during a load. The caller names every input
- DO NOT expose a public API whose only input is a directory path, or derive the identity of a component instance
  from a file path

Test: load a solution from memory and write it to memory, with no disk. Load the same solution from an environment and
from its source files: the two workspaces agree on everything the source files state.

### 5. Runtime-neutral core

A runtime is what a workload is deployed to and does not modify: the code a platform provides to run the workload. A
workload is the metadata and code in its own repository. Dataverse with its own UI is one runtime. The backend,
[TALXIS/backend](https://github.com/TALXIS/backend), and the frontend,
[TALXIS/base-controls](https://github.com/TALXIS/base-controls), are together another.

| Belongs to | Content |
|---|---|
| The core package | Concepts of the solution framework: solutions, publishers, managed and unmanaged layers, component types, dependencies |
| A runtime profile | Component type codes, system entities and attributes, a base language, how an environment stores things |

- DO add support for another runtime as an addition, without a breaking change
- DO NOT identify a component type by its Dataverse component type code, or put Dataverse facts in the core package,
  in validation rules or in merging
- DO treat Dataverse's formats and wire shapes the same way as Dataverse facts. The repositories exchange metadata in
  them today, and they are supported in full, in the format packages and the API packages. A format or an API that
  TALXIS controls is one more format package or API package over the same metadata

Test: the line of code under review is true on a runtime other than Dataverse. A line that is not belongs in the
Dataverse runtime profile or in a format package.

### 6. Open meta model

A component type is described by a component type definition, which is data. Built-in component types ship their
component type definitions with the kernel. Configured component types are defined by solution metadata: in Dataverse
terms, a solution-aware entity and its `solutioncomponentconfiguration`.

- DO introduce a new concept as a configured component type. A solution that uses the configured component type still
  imports into Dataverse, where its component instances are plain data until a runtime gives them behavior
- DO NOT add a built-in component type where a configured component type suffices, or a registry that accepts only
  component types compiled into the kernel
- DO take a composite definition of a front end as a component instance of a configured component type, whose
  component type definition the front end publishes. The frontend
  ([TALXIS/base-controls](https://github.com/TALXIS/base-controls)) publishes a component type definition for each of
  its composites; the kernel reads, checks, resolves and serves these component instances as it does a form or a view,
  and knows nothing of how they are drawn

Test: a configured component type with no C# class in this repository is read, checked against its
component type definition, layered, written and served.

### 7. Workload contract

A workload is the same workload on a graphical front end, in a conversation, through an API and for an agent.

| Aspect | Content | Force |
|---|---|---|
| Behavior | What is required, valid, allowed and computed | Holds for every caller; enforced by the runtime |
| Presentation | Layout, order and formatting | Advice to a channel |

- DO describe once what a workload lets a caller do: its entities and attributes, queries, commands, and the
  business rules that govern them
- DO keep behavior apart from presentation
- DO NOT make a front end the only place a business rule holds. A front end may evaluate a business rule early to
  respond faster
- DO NOT allow a business rule on a form that an API call can bypass, a command that exists only as a script in one
  front end, or behavior without a declaration

Test: a caller that uses only an API gets the same refusals and computed values as the graphical front end. An agent
uses a workload through its workload contract, without a browser.

### 8. User layers

Dataverse has a system layer, managed layers and one unmanaged layer, and every user sees the same effective metadata.
The kernel allows user layers above them, each owned by a user or a team. Deployed metadata is the same for everyone,
enforced, and changed only through a deployment.

- DO compute effective metadata for a scope: everyone, a team, or one user in one app module
- DO hold the user layer of a team or a user as differences against what lies beneath, so that the user layer
  survives a deployment and removing it restores what lies beneath
- DO let deployed metadata decide what a user layer may change, as managed properties do
- DO NOT make the data model, security or behavior personal. Presentation can be
- DO NOT assume in a consumer that the effective metadata is the same for everyone, hard-code the list of scopes in
  the resolution of user layers, or write a personal change into a solution

Test: resolution with no user layers gives exactly what Dataverse gives. A new scope adds no code to resolution.

### 9. Performance and size

- DO carry a change to one component instance through to the effective metadata, the diagnostics and the metadata API in
  well under one second on a large workspace
- DO load a typical solution cold in well under one second
- DO publish each state of the effective metadata as a metadata version and report what changed since a given
  metadata version
- DO recompute only what a change affected
- DO look up through an index, never a scan
- DO compile the core package for the browser, proven by continuous integration
- DO NOT give the core package a nupkg dependency, reflection-based discovery or serialization, code generated at run
  time or static mutable state
- DO NOT make a full reload from disk the only way to see a change
- DO NOT leave the budgets for time and size until after a process host exists

The budgets are numbers in [roadmap.md](roadmap.md#budgets), checked by tests. A simple implementation that meets them
is enough.

### 10. Nupkg and repository responsibilities

The solution framework stays apart from everything that uses it: a build SDK orchestrates a build, a template pack
holds content, a command line tool hosts commands.

- DO make a nupkg depend only on what it needs, and keep validation rules about a neighboring concern with that
  concern
- DO give every piece of knowledge one home, in code as in documents ([code rules](code-rules.md))
- DO add to the kernel what a consumer needs and the kernel lacks
- DO NOT store business data, run business logic or render UI in the kernel
- DO NOT make the kernel aware of templates, commands, MSBuild, HTTP, a transport or a particular front end
- DO NOT hold knowledge of the solution framework or of a file layout in a consumer, or parse or patch a solution
  there
- DO NOT widen this repository because code was convenient to write in it
- DO NOT combine the copies of an entity from several solutions in a consumer because the kernel does not resolve
  them. Make the kernel resolve them

Test: work in the kernel lets code be deleted from its consumers.

### 11. Use by agents

The same tools serve building a new workload and changing one that has run for years, where an agent in a container
reads the workload, finds the cause of a reported defect and proposes a change.

- DO make every check runnable offline, in a process that starts fast or stays warm
- DO report a problem as a diagnostic with a stable code, its component instance and a position
- DO make output deterministic and machine-readable
- DO let an agent find out from the tools themselves what exists and what it can do
- DO answer what an agent would otherwise ask an environment: why a property of a component instance has its value
  and which solution sets it, what uses a component instance, and what differs between two states of a workload, such
  as two commits, or the source files and an environment
- DO NOT require an environment for a check that the metadata can decide
- DO NOT leave to an import an error the kernel has the facts to catch
- DO NOT leave an answer only in a person's memory of the workload

## Review checklist

The description of a pull request states each of the following items that applies to the change. The last column
names the principles concerned.

| # | Subject | Statement | Principles |
|---|---|---|---|
| 1 | Milestone | The milestone of [roadmap.md](roadmap.md) it serves; if none, the consumer blocked without it | |
| 2 | Meaning or bytes | Whether it puts a fact into the metadata or only moves text between files | 1 |
| 3 | Second metadata source, second format | Whether it works for metadata from a solution nupkg or a live environment, and for a format other than the SolutionPackager folder | 1, 4 |
| 4 | Evidence | The documentation, recorded fixture or conformance row for a claim about Dataverse's behavior | 2 |
| 5 | Whole workload | Whether it holds for a component instance from a solution the workspace depends on, and tells unknown from absent | 3 |
| 6 | Runtime | Whether anything specific to Dataverse is outside the runtime profile and the format packages | 5 |
| 7 | Every channel | Whether behavior it adds holds for a caller that never opens a form | 7 |
| 8 | User layers | Whether it assumes the same effective metadata for everyone or a fixed set of scopes | 8 |
| 9 | Core | Whether the core package gains a nupkg dependency, file access, reflection, static state or a member per component type | 6, 9 |
| 10 | Cost | Its effect on load time, on the time from a change to its diagnostics, and on the size of the core package | 9 |
| 11 | Seam | Whether it belongs on the other side of a seam | 10 |
| 12 | Consumers | The consumer code it lets be deleted; whether anything it adds already exists elsewhere | 10 |
| 13 | Check | What fails when a code rule or boundary it adds is broken | [code rules](code-rules.md) |
| 14 | Breaking | Whether it breaks a consumer of the public API; the matching change for that consumer comes with it | |
| 15 | Agent | Whether an agent in an offline container can use it and check the result | 11 |
| 16 | Conformance and gaps | The rows of [conformance.md](conformance.md) and [gaps.md](gaps.md) it changes, removes or adds | 2 |

A change that fixes a real problem for a consumer may be right although it answers "bytes" in item 2 or "only this
format" in item 3. The description of its pull request says so and names what will replace the change.
