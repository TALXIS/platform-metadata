# Architecture

This document describes the intended structure of the kernel: its tiers, what each tier may know, the metadata, and how
a workspace is assembled. [direction.md](direction.md) gives the reasons. [effective-metadata.md](effective-metadata.md)
covers what the kernel does with loaded metadata: solution layers, effective metadata, dependencies, changes and process
hosts.

## Structure

From the top down:

| Tier | Holds |
|---|---|
| Process hosts | The command line, the build SDK, editors, servers. They live in other repositories |
| API packages | Language features, the metadata API, solution messages, the workload contract. No process, no transport |
| Generators | Generators of typed C# and TypeScript code |
| Validation rules | Checks over the workspace and the effective metadata |
| Metadata sources | File sets, solution nupkgs, a live environment |
| Formats | Format packages: the SolutionPackager folder, the solution zip, others |
| Runtime profiles | Dataverse: component type codes, system entities and attributes, a base language |
| Core | Component types, component instances, solutions, solution layers, dependencies, effective metadata, metadata deltas, workspace edits, diagnostics |

A tier depends only on the tiers below it. Core depends on nothing.

| Tier | Knows the runtime | Knows a format | May touch files or the network |
|---|---|---|---|
| Core | no | no | no |
| A runtime profile | its own | no | no |
| A format package | its runtime's | its own | only through a file set |
| A source package | only where its metadata source requires it | no | yes, when the caller asks |
| Validation rules | only validation rules that live in a runtime profile | no | no |
| API packages | The metadata API and the solution messages use Dataverse's shapes. Language features and the workload contract are neutral | no | no |
| A generator | the SDK its output targets | no | no; it returns text |

Validation rules are a role, not one nupkg: a validation rule lives with the component type or the nupkg it concerns.

- DO NOT use a component type code, a system attribute, a path, a file name or a folder layout outside the runtime
  profile or the format package that owns it

## Component types

Every component instance belongs to a component type. A component type has a component type definition: its name, its
parent component type if any, how its component instances are identified, and what they consist of. The
component type definition is data. The kernel ships the component type definitions of the built-in component types. The
others, the configured component types, are defined in solution metadata, which is their source of truth: in a
Dataverse solution, a solution-aware entity with its `solutioncomponentconfiguration` record.

- DO identify a component type by its name. A component type code is a fact about one Dataverse environment:
  component elements such as form tabs have none, and Dataverse assigns component type codes to configured
  component types per environment
- DO take component type definitions from the effective metadata of the whole workspace, dependencies included. A
  configured component type is usually defined in a different solution from its component instances
- DO keep a configured component type fully usable without a C# class. Its component instances are records of its
  entity, and the kernel reads their values by the logical names of that entity's attributes
- DO let the component type definition win where a C# class with typed properties disagrees with it, and report the
  disagreement
- DO pass the registry of component types to the code that needs it, as an argument. The registry belongs to a
  workspace and is not static
- DO write readers, validation rules, workspace edits and queries against the abstraction over component types, which
  works the same for every component type
- DO add a component type by adding files. Nothing outside the component type's own folder changes
- DO remove a component instance's subcomponents and component elements with it
- DO select the code that merges the solution layers of a component instance by its component type
- DO assemble the default registries and validation rules in one place, for callers that want the defaults

### Component types in Dataverse

This section applies only to the Dataverse runtime profile and the formats that serialize Dataverse solutions.

| Kind | Component type code | Component type definition and layout |
|---|---|---|
| Platform component types | Fixed, well-known | Their component instances are in `customizations.xml`, with static XML schemas. SolutionPackager splits them into one file per component instance |
| Code components (66), canvas apps (300), environment variables (380) and the like | Fixed | Files of their own, and handling of their own in Dataverse |
| Configured component types | Assigned at run time, when the environment's `solutioncomponentconfiguration` record registers the component type; can differ between environments, so a configured component type is identified by name | No static XML schema. The root XML element is named after the entity of the component type and its child XML elements after that entity's attributes, so the entity's metadata serves as the XML schema. The publisher of the configured component type chooses XML or JSON for its component instances |

Component instances of configured component types are laid out in source files as their
`solutioncomponentconfiguration` record says:

- one file per component instance, `<entity set>/<key>/<logical name>.xml`, or one file for all component instances of
  an entity, `Assets/<entity set>.xml`
- subcomponents in the same shape inside the folder of their parent component instance
- component instances optionally as JSON or YAML
- a one-to-one subcomponent optionally in the folder of its parent component instance, without a `<key>` folder
- the value of a memo or file attribute optionally as a separate file beside the file of its component instance
- associations between component instances as relationship XML elements in `Customizations.xml`

## Metadata

- DO identify a component instance by the name of its component type and its component instance id
- DO compare GUID component instance ids ignoring case and formatting. Other component instance ids compare exactly,
  with case
- DO include the parent component instance in the component instance id of a subcomponent. Attributes with the same
  logical name in different entities are different component instances
- DO give a C# type to what others rely on: identity, names, labels in every language, attribute types and each
  reference to another component instance
- DO build the dependency graph from references in the metadata, never by searching text
- DO let a component type definition state which properties and component elements of its component instances are
  behavior and which are presentation. Behavior is what is required, valid, allowed or computed, declared so that a
  runtime can enforce it for every caller; presentation is layout, order and formatting
- DO record the origin of a component instance as the identity of its metadata source and a position in it, for
  diagnostics and for writing back
- DO NOT keep a file name, a document or a component type code in the loaded metadata
- DO follow the names of Dataverse's SDK and Web API, so that the metadata projects onto those shapes without
  translation

What the kernel does not give a C# type may be carried as a neutral tree, such as the body of a form or a sitemap. The
tree merges and serializes without the kernel knowing every kind of XML element in it. Component elements that tools
address, such as tabs, sections and control bindings, stay reachable as component elements with an identity.

### Component elements

A component element is a piece of a component instance without solution identity of its own. A form has tabs, form
columns, sections, form rows, cells and control bindings; a sitemap has areas, groups and subareas. The kernel
traverses, checks and changes a component element as it does a component instance, and a validation rule, a dependency
or a solution layer can point at it.

| Term | Meaning |
|---|---|
| Identity | Stable: names the same component element in every solution layer, in every metadata source and after every change |
| Address | Locates a component element in one component instance as that component instance is at one point in time; may count positions |

- DO identify a component element by its kind, such as tab or section, and the value of its declared identity key,
  within its component instance. An identity key value is unique there only: the same values recur in copies of a form
- DO keep the place of a component element in the tree (tab, section, form row) out of its identity. A moved
  component element is the same component element in the metadata. A difference that Dataverse exports writes a move
  as a removal and an addition ([conformance](conformance.md#form-and-sitemap-differences))
- DO list the identity keys of each kind of component element in order of preference: an id, a name, whatever else the
  format offers. The first one present identifies the component element; the others stay usable for lookup, because
  scripts and code components address tabs, sections and control bindings by name through the Client API
- DO give a component element without a declared identity key, such as a form row, an address only: its nearest
  identified ancestor and the path below it with positions
- DO NOT point at an address from anything that must hold across changes or solution layers. A difference in a
  solution layer, a reference or a dependency points at an identified component element and states a placement
- DO use one identity for matching component elements across solution layers, addressing them in workspace edits and in
  the kernel's C# API, locating diagnostics and following references
- DO NOT add identity key values when reading a solution or writing it back unchanged. The workspace edit that creates,
  moves or changes a component element assigns a missing identity key value where the format allows one
- DO give the identity of a component element one canonical text form for diagnostics, the kernel's C# API and
  tools. In the metadata it is a value, not a string to be parsed

## Workloads

A workload is what a person works in: entities, the forms and views over them, navigation, commands and business
rules, presented through app modules and code apps. It is the same workload on a graphical front end, in a
conversation, through an API and for an agent.

The kernel describes a workload as its workload contract, computed from the effective metadata for whoever is asking
and in which app module:

- the entities it includes and what may be done with each
- for an entity, the attributes a form exposes, with their attribute types, requirement levels, default values and
  validation
- its views, as named queries with their attributes
- its commands, each with its parameters and the rule that says when it is available
- the business rules that govern all of these

| Channel | Presentation of the workload contract |
|---|---|
| Graphical front end | Adds the layout |
| Conversation or agent | Entities as resources, views as queries, commands as tools with JSON schemas derived from the metadata |
| API caller | The same metadata through the metadata API and the data API |

Presentation is metadata as well. What Dataverse declares, such as forms, views and sitemaps, belongs to built-in
component types. What a front end adds, such as a task plan, a map or the setup of a list, is a
configured component type whose component type definition the front end publishes. The kernel checks a
component instance of that configured component type against its component type definition and against the entities
and attributes it names. A layout is advice to a channel and never carries a business rule.

No channel carries logic of its own. The kernel produces the workload contract; reading and writing data, running
commands and enforcing business rules belong to the backend, which enforces the same business rules for every channel.
Logic that exists only in one front end, such as a script on a form or on a button, is outside the workload contract.
The kernel reports such logic, so that the behavior other channels lack is known.

## Code generation

Plug-ins, scripts, controls and tests are imperative code that names entities, attributes, option sets and messages. A
generator turns the effective metadata into C# or TypeScript types, so that the compiler checks that code against the
metadata. No environment is needed: the input is the workspace, dependencies included.

| Generated from | C# | TypeScript |
|---|---|---|
| Entity and its attributes | Early-bound class with typed properties | Interface for Web API payloads; attribute and control names of a form |
| Option set | Enumeration | Union or enumeration |
| Lookup and relationship | Typed reference and navigation | Typed reference and navigation |
| Custom API and action | Request and response classes | Request and response TypeScript types |
| Validation | | Schema for each entity's payload, for checks at run time |
| Data access of a code app | | A typed data model and typed access to the Web API, for the entities its solution project states |

- DO generate from the effective metadata, never from files or from an environment directly
- DO keep the C# output compatible with code written against the early-bound classes of Dataverse's own tooling, and the
  TypeScript output compatible with the Client API typings in common use, so that existing code compiles
- DO make output deterministic: stable order, no timestamps, no machine-specific content
- DO carry the component instance identity on every generated member, so that a symbol in code maps back to its
  component instance for impact analysis and rename ([external
  references](effective-metadata.md#references-from-outside-a-solution))
- DO let a project state which entities and messages it uses, and generate those only
- DO make the TypeScript output serve a code app, wherever it is hosted: the data model and data access such a
  code app generates from solution files today come from this generator
- DO regenerate from a metadata delta only what changed
- DO NOT edit generated code, or let a generator read or write files. A process host places the text
- DO build C# output from syntax nodes, not from text templates or CodeDOM
- DO emit one C# file for each entity

Test: removing or renaming an attribute fails the build of every plug-in and script that uses it, before any import.

## Formats

A format package reads a file set into the contributions of one solution and writes them back.

- DO write a component instance from the metadata alone
- DO keep byte preservation private to the format package. It may keep the original document of a component instance and
  patch it, so that unchanged content keeps its bytes, line endings and encoding
- DO report what the format package could not understand as diagnostics, and preserve it
- DO NOT drop an unknown XML element or a component instance of a component type the format package does not know, or
  fail a load because of one
- DO write only what changed. The workspace tells a writer which component instances changed
- DO write the files of one workspace edit through a transactional file set, so that a failure leaves no half-written
  solution
- DO give a format package one generic reader and writer driven by the component type definition. Most component types
  differ only in the name of their XML element, their folder and their file name pattern
- DO add an override only for a component type whose file layout differs in kind: an entity with its forms and views as
  files, an app module with its navigation, a binary beside a data file
- AVOID a reader or writer class for each component type

The formats, in the order they matter:

| Format | Description |
|---|---|
| SolutionPackager folder | The layout Dataverse's own tools unpack to. Every solution kept in source control is in it, so reading and writing it without noise is a hard constraint |
| Solution zip | The packed form that is imported and exported, and that a solution nupkg carries |
| Others | The source-control format of Dataverse's Git integration, a metadata snapshot format for fast start, and formats defined by TALXIS. A new format is a new format package and changes nothing else |

## Metadata sources

A metadata source supplies inputs and never decides what they mean.

| Metadata source | Content |
|---|---|
| File set | A directory, a set of files in memory, or a directory overlaid with documents open and unsaved in an editor. A transactional file set buffers writes and discards them when one fails. Format packages read from file sets only |
| Solution nupkgs | Nupkgs in a NuGet cache, each carrying one solution zip |
| Live environment | Metadata through the `RetrieveMetadataChanges` message, component instances as records by query, solutions and their component instances, and the component type definitions of configured component types. Refreshed incrementally with the `ServerVersionStamp` that this message returns |
| Metadata snapshot | Effective metadata saved earlier |

A live environment is a complete metadata source: a workload never kept in source control is loaded from it into a
workspace the same way as from source files, and can be written out as source files. A capture, the metadata loaded
from a live environment, records what it covers, and whether it holds the solution layers or only their effective
metadata. A live environment is also the metadata source for reference solution nupkgs of solutions that cannot be
obtained any other way, and the source files of a workload are compared with it to find drift.

- DO NOT trigger a NuGet restore, a download or an environment call from a load. The caller names every input
- DO NOT send any request when offline

## Workspace

A workspace is everything needed to know what a workload amounts to: the solutions being built and every solution
they depend on.

### Solutions in a workspace

| Kind | Meaning |
|---|---|
| Solution being built | A solution project in source control. It can be changed |
| Reference solution | Everything else the solutions being built depend on: Dataverse's own solutions, other vendors' solutions, and solutions of the same organization built elsewhere. Read-only, with its solution layers below those of the solutions that depend on it, never deployed from the workspace |

### Dependency declaration

A solution project declares its direct dependencies the way any project does: a project reference to a solution in the
same repository, or a reference to a solution nupkg. It does not list what its dependencies depend on.

- DO load the transitive closure of a solution, each dependency once however many paths lead to it, and nothing else
- DO NOT evaluate project files or talk to a NuGet feed in the kernel. NuGet restore in the build resolves the nupkgs;
  the build integration reads the resolved graph, with the package version of each nupkg and its location in the
  NuGet cache, and hands it to the kernel
- DO declare the dependencies of a solution nupkg in the nupkg. The resolved graph stops at a solution nupkg that omits
  them
- DO accept a PD package as another entry point. It names the solutions it installs and their order
- DO report as an error a component instance that needs something from a solution that is not referenced, and a
  reference cycle

The declared references and the component instance dependencies are two graphs. References say which solutions are
available; component instance dependencies say what is used.

### Solution nupkgs

A solution nupkg carries one solution: its identity and solution version, the solutions it depends on, and its content.
With every dependency available as a solution nupkg, the kernel loads and checks the whole workload from the NuGet
cache, offline.

| Kind | Content | Use |
|---|---|---|
| Full solution nupkg | The solution as it is deployed | A dependency to check against, and the thing to install |
| Reference solution nupkg | Only the metadata needed to resolve and check references against the solution, as a reference assembly holds signatures without code | Never installed. Brings in Dataverse's own solutions and third-party solutions that cannot be redistributed |

### Coverage

A lookup answers found, not found, or unknown. Unknown means the loaded metadata does not cover the question: a
dependency is missing from the workspace, or a reference solution nupkg or a capture is partial. Each loaded solution
records its coverage.

- DO report "does not exist" only when the dependency closure is complete for that question, and incomplete coverage
  otherwise

## Diagnostics and validation rules

A diagnostic has a diagnostic code, a severity, the component instance it is about, optionally a path inside the
component instance, and a position with a range in the source file it came from. Readers and validation rules report
the same C# type; there is no second C# type for results.

- DO give every validation rule a descriptor with its diagnostic code, title and default severity
- DO NOT reuse a diagnostic code or change its meaning
- DO name the workspace edit that fixes a diagnostic, where one exists
- DO keep validation rules about the metadata neutral to the runtime. A validation rule that holds only on Dataverse
  lives in the Dataverse runtime profile, under that profile's diagnostic codes
- DO give a validation rule read-only access to the effective metadata and to the component instance it checks
- DO make a validation rule declare what it reads, so that after a change only the validation rules whose inputs
  changed run again
- DO add validation rules from outside through one explicit entry point, the same one the kernel's own validation
  rules use
- DO NOT put code that loads validation rules in core. It lives in its own nupkg
- DO report as a warning an XML file whose root XML element no XML schema declares. A component instance of a
  component type the kernel does not know must not fail validation
- DO NOT check a component instance of a configured component type against an embedded XML schema. The kernel checks
  it against the metadata of its entity

### Extensions

- DO write an extension as a library that references core and adds validation rules, and C# classes for the configured
  component types its solutions define
- DO register an extension through one entry point that a C# attribute on its assembly names
- DO let each process host decide how it finds extensions: an MSBuild item, a command line option, a project setting
- DO NOT let a reused build process lock an extension's assembly or load it twice

## Portability and performance

- DO target core at the lowest common denominator its consumers need, including build tasks and plug-in sandboxes
- DO NOT give core a dependency
- DO keep core safe for trimming and ahead-of-time compilation, and able to run in a browser: no reflection-based
  discovery or serialization, and no code generated at run time
- DO NOT use static mutable state. Registries and sets of validation rules are passed in
- DO perform once any expensive work that does not depend on the input, such as compiling XML schemas
- DO read and parse a file only once for each state of its content

The numbers are in [roadmap.md](roadmap.md#budgets).
