# Effective metadata

This document describes what the kernel does with loaded metadata: layering, effective metadata, dependencies, changes,
workspace edits and the API packages that process hosts expose. It is the intended design. [direction.md](direction.md)
gives the reasons, and [architecture.md](architecture.md) describes the tiers and how a workspace is assembled.

## Data flow

| Step | Done by |
|---|---|
| 1. The resolved graph of solutions | Metadata sources, the build integration |
| 2. Contributions, one set for each solution | Formats |
| 3. Solution layers, in import order | Core |
| 4. Effective metadata, version N | Core |
| 5. The dependency graph and diagnostics | Core, validation rules |

A change produces version N+1 and a metadata delta, and only what depends on it is recomputed.

Each step is a pure function of the one before it. Nothing downstream reads files, and nothing upstream knows who is
reading.

## Solution layers

The kernel reproduces Dataverse's layering
([solution layers](https://learn.microsoft.com/power-platform/alm/solution-layers-alm),
[how managed solutions are merged](https://learn.microsoft.com/power-platform/alm/how-managed-solutions-merged)). An
undocumented detail is stated in [conformance.md](conformance.md) as observed or assumed and built on. A fixture
recorded from an environment then confirms or corrects it.

### Kinds and order

| Position | Solution layer | Content |
|---|---|---|
| Bottom | System layer | What the platform itself defines |
| Middle | Managed layers | One for each managed solution, in the order the solutions were installed |
| Top | Unmanaged layer | One unmanaged layer, shared by every unmanaged solution |

The kind says how a solution layer was imported. Whose it is has names of its own, seen from the owner of the
environment:

| Name | Whose | Kind |
|---|---|---|
| System layer | The runtime's own | Managed |
| Vendor layer | A first-party product of Microsoft, such as Dynamics 365 Sales, or the product of an independent software vendor | Managed |
| Customer layer | A workload of the owner of the environment | Managed where installed, unmanaged where developed |
| User layer | One user or one team, above the solution layers ([user layers](#user-layers)) | Data, not a solution |

In a workspace the order comes from what would decide it in an environment:

- a solution installs after the solutions it depends on
- a PD package states the order of the solutions it installs
- an environment used as a metadata source has recorded the order it used

Where none of these fixes the order of two solutions and the result depends on it, the kernel reports it and does not
pick an order.

Install order is not the only input in Dataverse. The import message can ask for a position (`LayerDesiredOrder`), and
a patch or a holding solution sits next to its parent. Other inputs are listed under
[open questions](#open-questions).

The same solution is unmanaged where it is developed and managed where it is installed. Both projections come from the
same contributions.

| Projection | Solution layers |
|---|---|
| As developed | Reference solutions are managed layers. The solutions being built share the unmanaged layer, and each solution project holds its own copy of its component instances. Copies of one component instance that disagree are reported, because an environment would hold only one |
| As installed | Every solution is a managed layer, in import order |

### Component instance stacks

Layering is per component instance, at Dataverse's granularity: an entity, each of its attributes, relationships and
alternate keys, and each of its forms and views have stacks of their own. A solution can include an entity without its
attributes, or with only some of them, so the effective entity is assembled: entity-level properties from the entity's
stack, and every attribute, relationship, alternate key, form and view from its own. A partial entity in an upper
solution layer never removes what a lower solution layer defined.

### Resolution

| Layer merge behavior | Applies to | Meaning |
|---|---|---|
| Top wins | Most component types | The effective component instance is the one in the topmost solution layer that has it |
| Merged | The types Dataverse merges: forms, sitemaps, app modules, ribbons | The solution layers are combined |
| Combined options | Option sets | Every option a managed solution defines is available; uninstalling a solution returns the options to what they were |
| By kind of role | Security roles | A custom role is replaced, a predefined role is merged |
| By language | Labels | [Labels](#labels) |

### Solution actions

A merged component instance travels in a managed solution as a difference: one solution layer brings a form, another
only the section it adds to that form. The difference marks each node as added, modified or removed, and carries
ordinals that place nodes among their siblings. An unmarked node is only the path to a marked one.

| Step | Effect |
|---|---|
| Packaging | Computes the difference between the component instance in the solution and the one it was built on |
| Installing | Applies the difference to what the environment has |
| Uninstalling | Removes what that solution added and nothing else |

- DO match nodes by identity, never by position where an identity exists
  ([component elements](architecture.md#component-elements)). Dataverse matches a node among the siblings under a
  matched parent, so its format writes a move as a removal and an addition
- DO report a mark whose target is absent. It changes nothing and never falls on a neighbor
- DO merge forms section by section. An unmanaged change to a section conceals what managed layers do to it, later
  updates included; unchanged sections keep receiving them
- DO keep what cannot be merged. As Dataverse does, put the component elements of a form that cannot be merged on a
  tab of their own for someone to place, and report it
- DO put a new sitemap element at the bottom of its container unless the difference places it
- DO compute the contribution of an unmanaged solution, whose source files hold the whole component instance, as the
  difference from what lies beneath it

Applying a difference and computing one are exact inverses, and both match Dataverse: the computed difference of a
managed solution is the one Dataverse exports, and applying a difference gives the component instance Dataverse shows.
Fixtures recorded from an environment prove this for every case above, in both directions. Both directions are needed:
to resolve solution layers, to write a managed solution, and to say what an edit to an inherited component instance adds
to the solution being edited.

### Managed properties

A managed component instance says which of its properties a solution layer above may change. The kernel reads managed
properties with the component instance and applies them when it composes a solution layer over a managed layer. A change
they forbid has the effect it has in Dataverse, and the kernel reports it.

### Solution operations

| Operation | Effect on the solution layers |
|---|---|
| Install | Adds a solution layer for every component instance of the solution, above what is installed |
| Update | Replaces the solution's layers with the new version's. Component instances the new version lacks stay |
| Upgrade | As update, then removes the component instances the new version no longer contains. Staging holds the new version beside the old one until the upgrade is applied |
| Patch | Adds or updates component instances of its parent solution. Removes nothing |
| Uninstall | Removes the solution's layers. Component instances left with no solution layer are deleted; the rest resolve again from the solution layers that remain. Refused while a component instance outside it depends on one of its component instances |
| Removing unmanaged changes | Drops the unmanaged layer of one component instance, so the managed layers show through |

Upgrade and patch need the difference between two versions of the same solution. Uninstall needs the dependency
graph.

- DO refuse, with a diagnostic, an operation the kernel cannot reproduce faithfully
- DO NOT approximate an operation

### Workspace and environment

Solutions reach the solution layers in two ways, and the solution layers are the same in both.

| Origin | Solution layers |
|---|---|
| Workspace | Declared: solutions and their order follow from projects, solution nupkgs and references, and the solution layers are computed from them afresh |
| Environment | A history: solutions were installed, upgraded and removed one after another, and the solution layers are what that history left |

For an environment the kernel keeps the state the next operation needs: for each installed solution its version, its
solution layers and the content it was installed from. With it, an import processes only the component instances that
changed since the last one, as Dataverse does; an upgrade knows what to remove; an uninstall restores what lies beneath.
The state is a value that can be saved and loaded, and the process host keeps it.

An environment changes only through solution operations, which is what makes deployed metadata enforced
([user layers](#user-layers)).

### User layers

Dataverse's stack ends at the unmanaged layer, and everyone sees the same result. The kernel allows user layers above
it, owned by a team or by one user. Nothing beneath changes: a stack resolved without user layers gives exactly
Dataverse's result.

| Term | Meaning |
|---|---|
| Deployed metadata | Everything the solutions amount to: the same for everyone, enforced, changed only through a deployment |
| User layer | A difference against what lies beneath, in the form a managed layer of a merged component instance uses |

- DO apply a user layer again after a deployment changes the component instance beneath it. A component element that
  no longer has an anchor is dropped and reported to the owner of the user layer
- DO let deployed metadata decide what a user layer may change, as managed properties do for solution layers. A
  property or a component element is enforced, open to a team, or open to each user
- DO ignore and report a difference that touches an enforced property or component element
- DO put presentation only in a user layer: the layout of a form, the attributes, order and filter of a view,
  navigation, the arrangement of commands, formatting. The data model, security and behavior are deployed metadata
- DO let a person keep several variants of a component instance, choose the active one, and reset by removing the
  user layer
- DO NOT put a user layer into a solution. It is data, stored by a data service with the user or team it belongs to
- DO resolve user layers in the kernel, which receives them as contributions with the user or team that owns them.
  Resolution also runs in a browser, so a front end can apply a user layer where the runtime knows nothing about it

## Effective metadata

The effective metadata is the result of resolving every stack: what an environment with these solutions would report.
Every consumer reads this result, and none combines copies of a component instance its own way.

| Property | Meaning |
|---|---|
| For a resolution context | The deployed metadata is shared by everyone. A request names who is asking and in which app module, and gets the deployed metadata with the user layers that apply and without what that person may not see. The deployed metadata is computed once; a resolution context adds only its own differences |
| Read-only | Changes go through operations on a solution |
| Versioned | A reader sees one version, never a mixture. A version is cheap to keep while someone still reads it |
| Explained | Every value can say which solution layer it comes from, and what lies beneath it |
| Covered | A lookup answers found, not found or unknown ([coverage](architecture.md#coverage)) |
| Indexed | By identity and by the relations queries follow: an entity's attributes, forms and views, an app module's component instances, everything a solution contains |
| Complete for the metadata API | Values that Dataverse derives are filled in, such as a lookup's targets from its relationships |

## Dependencies

### Between component instances

A component instance depends on another when it refers to it. References are members of component instances, so the
graph is built from the effective metadata and kept up to date with it. Dependency kinds follow Dataverse's.

| Component type | Depends on |
|---|---|
| Control binding | An attribute |
| View | The attributes it shows and filters by |
| Relationship | Both entities |
| Sitemap entry | An entity |
| App module | Its component instances |
| Plug-in step | Its message, entity and plug-in type |
| Attribute | A global option set |

### Between solutions

Solution dependencies are derived: a solution depends on another when one of its component instances needs a
component instance the other provides. They are compared with what the solution declares: the references of its
solution project, and the missing dependencies recorded in its manifest.

### References from outside a solution

Documents outside a solution refer to component instances. An acceptance test names an app module, a tab or an
attribute. A script or a plug-in names an entity and its attributes. A description of a business process names the
component instances that implement the process. Code outside the kernel finds each such reference and reports it as a
document, a position and a component instance identity, and the kernel resolves it against the effective metadata.

- DO report an external reference that resolves to nothing as a diagnostic at its position
- DO include external references in impact analysis and in rename
- DO NOT make the kernel read the format of such a document. Code outside the kernel does

### Uses of the graph

| Use | Description |
|---|---|
| Missing dependencies | A reference that resolves to nothing, or to a solution that is not referenced |
| Order | A solution cannot install before what it needs |
| Removal | A component instance or a solution cannot be removed while something depends on it |
| Impact | Everything that uses a component instance, across solutions, before it is changed |
| Invalidation | After a change, what has to be checked again |
| Refactoring | Renaming a component instance changes every reference to it |

## Changes

A change is anything that alters a contribution: an edited file, a document changed in an editor, a workspace edit, a
solution installed or removed, a refreshed capture. It produces a new version of the effective metadata and a metadata
delta: the component instances added, changed or removed, and for a changed component instance what changed in it. Only
the stacks the change touches are resolved again, only the edges of those component instances are rebuilt, and only the
validation rules that read them run again.

Metadata deltas make up the kernel's change feed.

| Consumer | Turns the metadata delta into |
|---|---|
| Language server | Refreshed diagnostics |
| Metadata API | A new version stamp and the answer to "what changed since" |
| Data service | Database schema changes |

The feed follows Dataverse's metadata change tracking: a client presents the version it has and receives what was
added or changed and the identifiers of what was deleted. A client written against Dataverse's refresh works
unchanged.

### Version publication

- DO publish whole versions only. An edit that spans several files, a workspace edit or a branch switch is one version
- DO show a reader one version, never a mixture of two
- DO keep the last readable state of a component instance whose source file became unreadable, and report the diagnostic
- DO NOT publish a version for a change that leaves the metadata equal, such as a rewritten file with the same content

Test: after any sequence of changes that leaves every source file readable, the incremental state equals a fresh load of
the final source files. A source file that became unreadable keeps its last readable state, which a fresh load cannot
have; that case has a test of its own.

### State comparison

Anything that resolves to effective metadata can be compared with anything else that does: the working tree of a
workspace, a commit, a solution nupkg version, an environment, a metadata snapshot. The result is a metadata delta in
component instances and their component elements, not lines of text.

- DO give every component instance a content hash of its metadata, independent of format, so that equal
  component instances are found without a structural comparison
- DO compare states from different metadata sources: a commit with an environment, a solution nupkg version with a
  working tree

| Use | States compared |
|---|---|
| Review | The base and the head of a pull request |
| Drift | The source files and an environment |
| Upgrade preview | The installed version of a solution and the next one |
| Delta delivery | The state to deliver and the state of the target environment |

### Delta delivery

An import costs time in proportion to the size of the solution. A development environment needs only what changed.

- DO produce, from a metadata delta, a solution that holds only the changed component instances, in the shape Dataverse
  accepts for an update, with the list of component instances to delete and the list to publish
- DO record what was delivered to each environment, so that the next comparison needs no capture
- DO compare that record with the environment before a delivery and report drift
- CONSIDER delta delivery for development environments only. A release ships whole solution versions
- CONSIDER changing metadata in a development environment directly through its API where an import is too slow
- DO state how Dataverse treats a partial solution as a row of [conformance.md](conformance.md) before delta delivery
  depends on it, and record a fixture for it

## Workspace edits and writing back

A workspace edit is a named change to a workspace: create an entity, add an attribute, place a control on a form, add
an entity to an app module. It is the same whether invoked from a library call, a command or a language server.

- DO describe a workspace edit as data: the component types it applies to, its parameters and what it produces. A
  command line or an editor then lists what can be done without code for each type, and configured component types get
  the generic workspace edits
- DO aim a workspace edit at one solution being built in the workspace, never at a reference solution
- DO extend an inherited component instance the way Dataverse exports it from an unmanaged solution: an entity another
  solution owns appears in the target as a shell with only the target's own attributes, and a changed form appears in
  full
- DO NOT copy the effective component instance into the target
- DO apply a workspace edit to the metadata and validate the result in the same workspace before writing
- DO touch only the files the change requires
- DO refuse a write when a file changed underneath since it was read
- DO require the caller to name the solution to write when a workspace holds several
- DO write a solution from its own contributions, never from the effective metadata

## Process hosts

The kernel has no process of its own. Four API packages turn it into something a process host can expose; none contains
a transport.

### Language features

A language server gives an editor or a coding agent feedback while files change, and a way to change the workspace
without knowing its file layout. It is the first process host of the path from a change to its consequences, and it
holds that path to its budget.

| Feature | Behavior |
|---|---|
| Documents | Open documents overlay the file set, saved or not. Every edit is a change |
| Diagnostics | Arrive for the edited file and for every file whose diagnostics depend on it: renaming an attribute of an entity reports the forms and views that still use the old name |
| Completion | Where a reference is expected: entities, attributes, relationships, option sets and their values, forms and views, control types |
| Navigation | From a reference to what it names and from a component instance to everything that uses it, across solutions and into reference solutions |
| Hover | The effective value and the solution layer it comes from |
| Workspace edits | Offered where they apply; return text edits for the client to apply |
| Rename | Follows the dependency graph |

### Metadata API

Requests in the shapes of Dataverse's Web API are answered from the effective metadata. The metadata API package maps a
request to a response; a local process, a service or a browser worker supplies the transport.

| Area | Content |
|---|---|
| Metadata | `EntityDefinitions` with attributes, alternate keys and relationships, `RelationshipDefinitions`, `GlobalOptionSetDefinitions`, with Dataverse's property names, derived types and query options |
| Component instance records | The records of the entities whose records are component instances, such as `systemform`, `savedquery`, `appmodule`, `sitemap`, `webresource`, with the attributes clients read. The data API serves them, projected from the effective metadata |
| Versions | A metadata version stamp on every answer, and "what changed since" |

### Solution messages

Dataverse's messages for the life of a solution are answered by applying solution operations to an environment's
state:

- import, as an install, an update or a holding solution
- staging of a solution, to learn what it contains and what it is missing
- upgrade, in one step or as a holding import followed by delete and promote
- uninstall
- export of an unmanaged solution, as managed or unmanaged, written by the solution zip format
- publish
- the dependency queries

A message is a name, its parameters and its response, independent of the wire. A process host binds the messages to
whatever its clients speak. Dataverse offers each of these messages through its SOAP organization service and through
its Web API, and its own .NET client uses the former, so a process host that wants existing tools to work needs both.

- DO return results in Dataverse's shapes: an import job with a result for every component instance, the records
  of solutions and their component instances, and the history of operations
- DO refuse for the same causes as Dataverse: a missing dependency, a lower version, a component instance that something
  else depends on
- DO use Dataverse's error code where Dataverse documents one
- DO process a PD package as a sequence of these messages in the order it states, each with the decision an environment
  makes about versions already installed

With the metadata API, this is what a local stand-in for an environment needs from the kernel: a process that takes a
solution the way an environment does and reports the resulting metadata. A data API over a database provisioned from
the change feed completes it for tests. The process, its wire protocols, sign-in and the database belong to
the backend, outside this repository.

### Workload contract

An API package produces the workload contract of one workload for one resolution context, for any channel to present
([workloads](architecture.md#workloads)).

| Consumer | Receives |
|---|---|
| Graphical front end | The contract with layout, served through the metadata API and the data API |
| Conversation or agent | Entities as resources, views as queries, forms as the attributes a create or an update takes, and commands as tools, each with a JSON schema derived from the metadata. An agent works in an app module as a person does, without a browser |
| Any other client | The same metadata through the metadata API and the data API, so a front end written from scratch gets the same workload |

A server that agents connect to, the data API and the code that enforces the business rules belong to the backend. They
read the same contract, so a business rule cannot hold on one channel and not on another.

### Command line and build

A command line loads a workspace, runs workspace edits and validation rules, and prints diagnostics. A build does the
same for one project and its dependencies; its build integration knows how references to projects and nupkgs resolve.
Both are in other repositories.

## Metadata snapshots

Parsing source files is the slowest step and is not needed to answer a query. A metadata snapshot stores
effective metadata, or the contributions of one solution, in a form that loads without a parser for the format it was
read from.

- DO store component instances independently and address them by content, so that unchanged component instances are
  shared between versions and cached indefinitely
- DO include an index of component instances by type, by entity and by app module, so that a client fetches only
  what it needs
- DO tolerate additions to the format that a reader does not know
- DO describe a metadata snapshot by a manifest that lists each component instance with its type, identity, hash and
  size
- DO address a metadata snapshot by version, so that a client caches it as immutable
- DO let a client fetch the manifest, then only the indexes and component instances it needs, and start before the whole
  metadata snapshot has arrived
- DO store component instances in a compact binary form that needs no XML parser
- DO NOT treat a metadata snapshot as a source of truth. It is a cache of something that can be rebuilt from
  metadata sources

## Behavior notes

Claims about Dataverse that the design relies on. [conformance.md](conformance.md) lists each behavior with its
evidence (documented, observed or assumed) and where the code stands on it.

- DO build on an assumed behavior and say that it is assumed
- DO record a fixture from an environment for it, in both directions where a difference is involved. Where the fixture
  disagrees, the fixture wins

### Open questions

Not documented and not assumed.

- whether the position of a managed layer depends on its publisher
- how the ribbon differences of several solution layers combine
- which component types an upgrade compares when it skips unchanged component instances

### Resolution by component type

| Component type | Resolution |
|---|---|
| Entity, attribute, relationship | Top wins |
| Option set | Options of all solution layers combined |
| Plug-in assembly, plug-in step | Top wins |
| Web resource, workflow | Top wins |
| Security role | A custom role is replaced; a predefined role is merged |
| Form | Merge of differences |
| Sitemap | Merge of differences |
| App module | Merge of differences |
| Ribbon | Merge of differences |

### Labels

- The base language label is never removed by an import, even when labels are not merged
- With the localize option SolutionPackager also writes every language to RESX files, while the XML keeps them inline
- A missing base language label is created from the first label available
- Labels in languages the target does not have are dropped

Label elements differ between component types in the SolutionPackager format:

| Pattern | Elements | Used by |
|---|---|---|
| Pascal case | `<LocalizedNames>/<LocalizedName>` | entities, solutions, publishers, app modules |
| Lower case | `<labels>/<label>` | form tabs, sections and cells; options of option sets |
| Lower case | `<displaynames>/<displayname>` | attributes, display names of option sets |
| Titles | `<Titles>/<Title LCID="" Title="">` | sitemap groups |

### Configured component types

- Types with fixed codes have dedicated handling in Dataverse
- Configured component types are registered at run time, and their codes differ between environments
- Identity is by name, never by code
- One generic mechanism serializes every configured component type for source control
