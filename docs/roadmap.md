# Roadmap

This document lists the milestones by which the [direction](direction.md) is reached, in order: what each adds, the
principles it proves and its exit criteria. It also holds the budgets. It carries no dates and no status. What each
milestone still lacks is in [gaps.md](gaps.md); work in flight is in the issue tracker.

- DO reach every milestone through a thin slice first: one entity, one form and one view through the whole path, then
  wider

Milestones 1 to 4 build on each other. Milestones 5 to 9 are ordered by what they depend on and can overlap.

## 1. Metadata without files

The metadata needs no folder to come from and no document to be written from. Proves principles 1, 4 and 5.

Scope:

- component types identified by name, with a registry of component types that belongs to the workspace
- the workspace in core, with no path in it
- readers and writers that work on file sets, with an in-memory implementation
- writing a component instance from the metadata alone, and writing only what changed
- one diagnostic C# type for readers and validation rules

Exit criteria:

- a solution loads from memory and is written to memory
- reading, discarding the original documents, writing and reading again gives equal metadata, for every built-in
  component type
- a component instance created in memory is written, and a changed one touches only its own files
- an unchanged solution is written back without a changed byte
- no component type code, path or Dataverse fact appears outside the runtime profile and the format packages

## 2. Whole-workload workspace

A workspace holds the solutions being built and everything they depend on, layered the way an environment would hold
them. Proves principles 2, 3, 4 and 6.

Scope:

- the dependency closure from references to projects and solution nupkgs, resolved by NuGet restore in the build
- the solution zip as a format, so that a solution nupkg can be read
- reference solution nupkgs for solutions that are not built here, including Dataverse's own solutions
- a live environment as a metadata source: for a workload that has no source files, and to produce reference solution
  nupkgs
- solution layers in import order, one stack for each component instance at Dataverse's granularity, top-wins and
  merge of differences
- the effective metadata: read-only, versioned, explained and covered
- the dependency graph between component instances and between solutions, and validation rules that report what does not
  resolve
- configured component types, with component type definitions taken from the whole closure

Exit criteria, offline except where an environment is the metadata source:

- loading one solution loads its transitive dependencies, once each, from projects and from the NuGet cache
- a solution that extends a system entity and another vendor's entity validates with every reference resolved
- a reference that resolves to nothing is an error, and one that cannot be decided is reported as incomplete coverage
- the effective entity has the attributes of every solution that adds one
- forms, sitemaps, app modules and ribbons resolve as fixtures recorded from an environment say they do
- a solution loaded from an environment and the same solution loaded from its source files agree on everything the
  source files state
- a configured component type whose component type definition comes from a dependency is read, checked against its
  component type definition and written
- a workload captured from an environment is checked by the same validation rules as one loaded from source files

## 3. Feedback on edit

A language server over the kernel. It is the first process host that runs the whole path from a change to its
consequences, and this is the milestone at which that path has to meet its budget. Proves principles 9 and 11.

Scope:

- metadata versions and metadata deltas. Only what a change affects is recomputed: the component instance stacks
  ([effective metadata](effective-metadata.md#component-instance-stacks)), the edges of the dependency graph and the
  validation rules
- metadata version publication: whole metadata versions only, and the last readable state of a component instance kept
- comparison of any two states, and delivery of the difference to a development environment
- the API package for language features: documents, diagnostics, completion, navigation, hover
- workspace edits described as data, offered where they apply, returning text edits
- an editor extension, in its own repository, that starts the language server when it finds a solution manifest

Exit criteria:

- an edit to a file, saved or not, refreshes its diagnostics and those of every file that depends on it within the
  budget
- a broken reference is reported where it is written, with a range
- completion offers the entities and attributes of the whole workspace, dependencies included
- a workspace edit offered by the server changes the workspace and returns text edits that touch only the files it
  must
- a coding agent gets the same diagnostics after each edit that an editor does
- after any sequence of edits that leaves every file readable, the state the kernel built incrementally equals the state
  of a fresh load of the final files
- a workspace edit that writes several files produces one metadata version
- after a file becomes unreadable, the kernel keeps the previous state in place and reports a diagnostic
- a change to one component instance reaches a development environment as an import of that component instance alone

## 4. Offline loop

A workload is built or changed, checked, run and clicked through on one machine with no network.

Scope:

- workspace edits for the component instances a workload usually consists of, invoked through the command line
- code generation for C# and TypeScript from the effective metadata
- the metadata API package, served by the local process of the backend
- the first solution messages: import and uninstall of a solution zip into that process
- a front end that renders from the metadata API and from the data API, which serves sample data and the forms and views
  projected from the effective metadata

Exit criteria, in a container with no network. Criteria 4 to 7 are met together with milestones 1 and 2 of
the backend, which supplies the process and the data API; the kernel supplies the API packages they use.

1. an agent learns from the command line alone what it can build and how
2. it creates a solution with an entity, attributes, a relationship, a form, a view, an app module with a sitemap
   entry, a security role and a plug-in step, each as a workspace edit, in one process
3. validation reports every reference that does not resolve, with a diagnostic code, the component instance and a
   position, in a machine-readable form
4. a local process answers the metadata API and the data API from the workspace and a front end renders the
   app module from them, with no front end parsing solution files itself
5. a changed attribute label in a source file shows through the metadata API within the budget, without a restart
6. an acceptance test clicks through the app module, and the same test passes against Dataverse; a step that names an
   attribute that does not exist is reported before the test runs
7. a solution zip is imported into the local process through Dataverse's import message and uninstalled again, and
   the metadata API reports the result each time
8. the code of plug-ins, scripts and code apps in the workspace compiles against C# and TypeScript types generated from
   the workspace, and a removed attribute fails that build
9. given the repository of an existing workload and the description of a defect, the agent finds the component instance,
   is told why it has the value it has and which solution sets it, sees what the fix would affect, makes the change and
   validates it

## 5. Solution lifecycle

What happens to a workload over time, reproduced faithfully. Proves principle 2 in full.

Scope:

- managed properties
- install, update, upgrade, patch and uninstall against the state of an environment
- the difference between two solution versions of the same solution, so that an import processes only what changed
- the full set of solution messages, with Dataverse's results and refusals, and export
- PD packages as a sequence of messages
- Dataverse conformance fixtures recorded from environments

Exit criteria:

- each operation leaves the same effective metadata as the same operation in an environment, for the fixtures
- the kernel refuses a deployment that an environment would refuse, for the same cause, before it is tried on an
  environment
- an unmanaged solution exported after its import has the same content as the solution that was imported
- the kernel refuses an uninstall or removal that an environment would refuse, for the same dependency
- a change that managed properties forbid is reported

## 6. Metadata as a service

Scope:

- the change feed, stable enough that a data service and a program that caches metadata can rely on it
- a live environment kept current through its change tracking
- metadata snapshots for fast start
- the browser build answering the metadata API
- what a local environment needs to be complete: a database provisioned from the change feed, behind a data API

Exit criteria:

- a program written against Dataverse's metadata refresh (`RetrieveMetadataChanges`) works against the kernel unchanged
- a consumer of the change feed can derive every database schema change between two metadata versions
- the kernel answers the metadata API in a browser, within the budgets

## 7. Workload contract

Proves principles 6 and 7.

Scope:

- declarative business rules as a configured component type, with one meaning for every caller
- behavior told apart from presentation in forms, views and commands
- the API package for the workload contract
- a report of the behavior that exists only in one front end

Exit criteria:

- a business rule declared once refuses the same input from the graphical front end, from a call to the data API and
  from an agent
- an agent uses a workload through its workload contract, without a browser, and can do there what a person can
- a front end written against the metadata API and the data API alone gets the same workload
- for an existing workload, the kernel lists the logic that other channels will not have

## 8. Deployed metadata and user layers

Proves principle 8.

Scope:

- user layers above the solution layers, for a team and for one user
- what a user layer may change, declared in deployed metadata and enforced in resolution
- variants a person can switch between, and reset
- effective metadata for a resolution context

Exit criteria:

- a person's change to a form, a view, navigation or commands is seen by that person only
- a property or a component element that deployed metadata enforces cannot be changed by a user layer, and the
  attempt is reported
- a deployment that changes the component instance beneath keeps the personal change where it still applies
- removing the user layer restores what lies beneath, and resolving without user layers gives Dataverse's result

## 9. Additional formats and runtimes

Proves principles 1 and 5 in full.

Scope:

- a second on-disk format as a format package
- a runtime profile for a second runtime

Exit criterion: each is added without a change to core.

## Budgets

The targets are checked by tests in continuous integration. A large workspace is 35 solutions and about 2,000
component instances.

| What | Target |
|---|---|
| Cold load of a large workspace | under 1 s |
| One changed file, to the effective metadata and refreshed diagnostics | under 100 ms, never over 1 s |
| Lookup of a component instance by identity | constant time |
| Full validation of a large workspace, in a warm process | under 1 s |
| One workspace edit from a new process, written to disk | under 1 s |
| Comparison of two states of a large workspace | under 1 s |
| Cold load of a metadata snapshot of a typical solution (about 200 component instances) | under 100 ms |
| Import of a typical solution into a local environment | under 1 s |
| Dependencies of core | none |
| Size of core | a few hundred kilobytes |
| Browser build of core, the SolutionPackager format and the metadata API | trims with no warnings from this repository's code; under 3 MB compressed with the .NET runtime; ready in under 1 s |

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
