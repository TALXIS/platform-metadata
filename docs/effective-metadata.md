# Effective metadata

This document describes what the kernel does with loaded metadata: layering, effective metadata, dependencies, changes,
workspace edits and the API packages that process hosts expose. It is the intended design. [direction.md](direction.md)
gives the reasons, and [architecture.md](architecture.md) describes the tiers and how a workspace is assembled.

## Data flow

| Step | Done by |
|---|---|
| 1. The resolved graph of solutions | Metadata sources, the build integration |
| 2. Contributions, one set for each solution | Format packages |
| 3. Solution layers, in import order | Core |
| 4. Effective metadata, metadata version N | Core |
| 5. The dependency graph and diagnostics | Core, validation rules |

A change produces metadata version N+1 and a metadata delta, and the kernel recomputes only what depends on the change.

Each step is a pure function of the output of the step before it. Nothing after the format packages reads files, and
no step knows which steps read its output.

## Solution layers

The kernel reproduces how Dataverse stacks solution layers
([solution layers](https://learn.microsoft.com/power-platform/alm/solution-layers-alm),
[how managed solutions are merged](https://learn.microsoft.com/power-platform/alm/how-managed-solutions-merged)). A
detail that Microsoft does not document is stated in [conformance.md](conformance.md) as observed or assumed, and the
design builds on it. A fixture recorded from an environment then confirms or corrects it.

### Kinds and order

| Position | Solution layer | Content |
|---|---|---|
| Bottom | System layer | What Dataverse itself defines |
| Middle | Managed layers | One for each managed solution, in the order the solutions were installed |
| Top | Unmanaged layer | One unmanaged layer, shared by every unmanaged solution |

The kind, managed or unmanaged, says how a solution layer was imported. Whose solution layer it is has names of its
own, seen from the environment owner:

| Name | Whose | Kind |
|---|---|---|
| System layer | The runtime's own | Managed |
| Vendor layer | A first-party product of Microsoft, such as Dynamics 365 Sales, or the product of an independent software vendor | Managed |
| Customer layer | A workload of the environment owner | Managed where installed, unmanaged where developed |
| User layer | One user or one team, above the solution layers ([user layers](#user-layers)) | Data, not a solution |

In a workspace the order of the solution layers comes from what would decide it in an environment:

- a solution installs after the solutions it depends on
- a PD package states the order of the solutions it installs
- an environment used as a metadata source has recorded the order it used

Where none of these fixes the order of two solutions and the effective metadata depends on that order, the kernel
reports this and does not pick an order.

In Dataverse, install order is not the only input to the order of solution layers. The import message can ask for a
position (`LayerDesiredOrder`), and the solution layer of a patch or a holding solution sits next to that of its parent
solution. Other inputs are listed under [open questions](#open-questions).

The same solution is unmanaged where it is developed and managed where it is installed. Both projections come from the
same contributions.

| Projection | Solution layers |
|---|---|
| As developed | Reference solutions are managed layers. The solutions being built share the unmanaged layer, and each solution project holds its own copy of its component instances. The kernel reports copies of one component instance that disagree, because an environment would hold only one |
| As installed | Every solution is a managed layer, in import order |

### Component instance stacks

Layering is per component instance, at Dataverse's granularity: an entity, each of its attributes, relationships and
alternate keys, and each of its forms and views have stacks of solution layers of their own. A solution can include an
entity without its attributes, or with only some of them, so the kernel assembles the effective entity: entity-level
properties from the entity's stack, and every attribute, relationship, alternate key, form and view from its own stack.
A partial entity in an upper solution layer never removes what a lower solution layer defined.

### Resolution

| Layer merge behavior | Applies to | Meaning |
|---|---|---|
| Top wins | Most component types | The effective component instance is the one in the topmost solution layer that has it |
| Merged | The component types Dataverse merges: forms, sitemaps, app modules, ribbons | The solution layers are combined |
| Combined options | Option sets | Every option a managed solution defines is available; uninstalling a solution returns the options to what they were |
| By kind of role | Security roles | A custom role is replaced, a predefined role is merged |
| By language | Labels | [Labels](#labels) |

### Solution actions

A merged component instance travels in a managed solution as a difference: one solution layer brings a form, another
only the section it adds to that form. The difference marks XML elements as added, modified or removed, and carries
ordinals that place them among their sibling XML elements. An XML element without a mark is only the path to a marked
one.

| Step | Effect |
|---|---|
| Packaging | Computes the difference between the component instance in the solution and the one it was built on |
| Installing | Applies the difference to what the environment has |
| Uninstalling | Removes what that solution added and nothing else |

- DO match XML elements by identity, never by position where an identity exists
  ([component elements](architecture.md#component-elements)). Dataverse matches an XML element among the siblings
  under a matched parent, so a difference that Dataverse exports writes a move as a removal and an addition
- DO report a mark whose target XML element is absent. Such a mark changes nothing and never applies to a neighboring
  XML element
- DO merge forms section by section. An unmanaged change to a section conceals what managed layers do to that section,
  later updates included; unchanged sections keep receiving those updates
- DO keep what cannot be merged. As Dataverse does, put the component elements of a form that cannot be merged on a
  tab of their own for a person to place, and report them
- DO put a new component element of a sitemap at the bottom of its parent component element unless the difference
  places it
- DO compute the contribution of an unmanaged solution, whose source files hold the whole component instance, as the
  difference from what lies beneath it

Applying a difference and computing one are exact inverses, and both match Dataverse: the computed difference of a
managed solution is the one Dataverse exports, and applying a difference gives the component instance Dataverse shows.
Fixtures recorded from an environment prove this for every case above, in both directions. Both directions are needed:
to resolve solution layers, to write a managed solution, and to say what an edit to an inherited component instance adds
to the solution being edited.

### Managed properties

A component instance in a managed solution states, through its managed properties, which of its properties a
solution layer above it may change. The kernel reads managed properties with the component instance and applies them
when it composes a solution layer over a managed layer. A change that the managed properties forbid has the effect it
has in Dataverse, and the kernel reports it.

### Solution operations

| Operation | Effect on the solution layers |
|---|---|
| Install | Adds a solution layer for every component instance of the solution, above what is installed |
| Update | Replaces the solution layers of the solution with those of the new solution version. Component instances that the new solution version lacks stay |
| Upgrade | As update, then removes the component instances that the new solution version no longer contains. Stage for upgrade holds the new solution version beside the old one until the upgrade is applied |
| Patch | Adds or updates component instances of its parent solution. Removes nothing |
| Uninstall | Removes the solution layers of the solution. Component instances left with no solution layer are deleted; the rest resolve again from the solution layers that remain. Refused while a component instance outside the solution depends on one of its component instances |
| Removing unmanaged changes | Drops the unmanaged layer of one component instance, so the managed layers show through |

Upgrade and patch need the difference between two solution versions of the same solution. Uninstall needs the
dependency graph.

- DO refuse, with a diagnostic, an operation the kernel cannot reproduce faithfully
- DO NOT approximate an operation

### Workspace and environment

Solutions reach the solution layers in two ways, and the solution layers are the same in both.

| Origin | Solution layers |
|---|---|
| Workspace | Declared: solutions and their order follow from projects, solution nupkgs and references, and the kernel computes the solution layers from them afresh |
| Environment | A history: solutions were installed, upgraded and removed one after another, and the solution layers are what that history left |

For an environment the kernel keeps the state that the next solution operation needs: for each installed solution its
solution version, its solution layers and the content it was installed from. With this state, an import processes only
the component instances that changed since the last import, as Dataverse does; an upgrade knows what to remove; an
uninstall restores what lies beneath. The state is a value that can be saved and loaded, and the process host stores
it.

The metadata of an environment changes only through solution operations, which is what makes deployed metadata
enforced ([user layers](#user-layers)).

### User layers

In Dataverse, the stack of solution layers ends at the unmanaged layer, and everyone sees the same result. The kernel
allows user layers above the unmanaged layer, owned by a team or by one user. Nothing beneath changes: a stack resolved
without user layers gives exactly Dataverse's result.

| Term | Meaning |
|---|---|
| Deployed metadata | Everything the solutions amount to: the same for everyone, enforced, changed only through a deployment |
| User layer | A difference against what lies beneath, held the same way as the difference in a managed layer of a merged component instance |

- DO apply a user layer again after a deployment changes the component instance beneath it. A difference in the
  user layer whose component element is no longer present beneath it is dropped and reported to the user or team that
  owns the user layer
- DO let deployed metadata decide what a user layer may change, as managed properties do for solution layers. A
  property of a component instance or a component element is enforced, open to a team, or open to each user
- DO ignore and report a difference that touches an enforced property or component element
- DO put presentation only in a user layer: the layout of a form, the attributes, order and filter of a view,
  navigation, the arrangement of commands, formatting. The data model, security and behavior are deployed metadata
- DO let a person keep several variants of a component instance, choose the active one, and reset by removing the
  user layer
- DO NOT put a user layer into a solution. It is data, stored by a data service with the user or team it belongs to
- DO resolve user layers in the kernel, which receives them as contributions with the user or team that owns them.
  The kernel's resolution also runs in a browser, so a front end can apply a user layer where the runtime knows
  nothing about user layers

## Effective metadata

The effective metadata is the result of resolving every component instance stack: what an environment with these
solutions would report. Every consumer reads this result, and none combines copies of a component instance its own way.

| Property | Meaning |
|---|---|
| For a resolution context | The deployed metadata is shared by everyone. A request names its resolution context, who is asking and in which app module, and gets the deployed metadata with the user layers that apply and without what that person may not see. The kernel computes the deployed metadata once; a resolution context adds only its own differences |
| Read-only | Changes go through operations on a solution |
| Versioned | A reader sees one metadata version, never a mixture of two. A metadata version is cheap to keep while someone still reads it |
| Explained | Every value can say which solution layer it comes from, and what lies beneath it |
| Covered | A lookup answers found, not found or unknown ([coverage](architecture.md#coverage)) |
| Indexed | By identity and by the relations queries follow: an entity's attributes, forms and views, an app module's component instances, everything a solution contains |
| Complete for the metadata API | Values that Dataverse derives are filled in, such as a lookup's targets from its relationships |

## Dependencies

### Between component instances

A component instance depends on another when it refers to it. References are members of component instances, so the
kernel builds the dependency graph from the effective metadata and keeps it up to date with the effective metadata.
The kinds of dependency follow Dataverse's.

| Component type | Depends on |
|---|---|
| Control binding | An attribute |
| View | The attributes it shows and filters by |
| Relationship | Both entities |
| Subarea of a sitemap | An entity |
| App module | Its component instances |
| Plug-in step | Its message, its entity and its `plugintype` |
| Attribute | A global option set |

### Between solutions

The kernel derives the dependencies between solutions: a solution depends on another when one of its
component instances needs a component instance the other solution provides. The kernel compares them with what the
solution declares: the references of its solution project, and the missing dependencies recorded in its manifest.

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
solution installed or removed, a refreshed capture. It produces a new metadata version and a metadata delta: the
component instances added, changed or removed, and for a changed component instance what changed in it. The kernel
resolves again only the stacks the change touches, rebuilds only the dependency graph edges of those
component instances, and runs again only the validation rules that read them.

Metadata deltas make up the kernel's change feed.

| Consumer | Turns the metadata delta into |
|---|---|
| Language server | Refreshed diagnostics |
| Metadata API | A new metadata version stamp and the answer to "what changed since" |
| Data service | Database schema changes |

The change feed follows Dataverse's metadata change tracking, the `RetrieveMetadataChanges` message: a calling program
presents the metadata version stamp it has and receives what was added or changed and the ids of what was deleted. A
program written against Dataverse's metadata refresh works unchanged.

### Metadata version publication

- DO publish whole metadata versions only. An edit that spans several files, a workspace edit or a Git branch switch
  produces one metadata version
- DO show a reader one metadata version, never a mixture of two
- DO keep the last readable state of a component instance whose source file became unreadable, and report the
  diagnostic
- DO NOT publish a metadata version for a change that leaves the metadata equal, such as a rewritten file with the same
  content

Test: after any sequence of changes that leaves every source file readable, the state the kernel built incrementally
equals the state of a fresh load of the final source files. A source file that became unreadable keeps its last
readable state, which a fresh load cannot have; that case has a test of its own.

### State comparison

Anything that resolves to effective metadata can be compared with anything else that does: the working tree of a
workspace, a commit, one package version of a solution nupkg, an environment, a metadata snapshot. The result is a
metadata delta in component instances and their component elements, not lines of text.

- DO give every component instance a content hash of its metadata, independent of the format it was read from, so that
  equal component instances are found without a structural comparison
- DO compare states from different metadata sources: a commit with an environment, one package version of a
  solution nupkg with a working tree

| Use | States compared |
|---|---|
| Review | The base and the head of a pull request |
| Drift | The source files and an environment |
| Upgrade preview | The installed solution version of a solution and the next one |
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
an entity to an app module. It is the same whether invoked from a library call, a command of the command line or a
language server.

- DO describe a workspace edit as data: the component types it applies to, its parameters and what it produces. A
  command line or an editor then lists the workspace edits for each component type without code written for that
  component type, and configured component types get the generic workspace edits
- DO aim a workspace edit at one solution being built in the workspace, never at a reference solution
- DO extend an inherited component instance the way Dataverse exports it from an unmanaged solution: an entity another
  solution owns appears in the target solution as a shell with only the target solution's own attributes, and a
  changed form appears in full
- DO NOT copy the effective component instance into the target solution
- DO apply a workspace edit to the metadata and validate the result in the same workspace before writing
- DO touch only the files the change requires
- DO refuse a write when a file changed in its file set since the kernel read it
- DO require the caller to name the solution to write when a workspace holds several
- DO write a solution from its own contributions, never from the effective metadata

## Process hosts

The kernel has no process of its own. Four API packages turn it into something a process host can expose; none contains
a transport.

### Language features

A language server gives an editor or a coding agent feedback while files change, and a way to change the workspace
without knowing its file layout. It is the first process host that runs the whole path from a change to its
consequences, and it keeps that path within its budget.

| Feature | Behavior |
|---|---|
| Documents | Open documents overlay the file set, saved or not. Every edit is a change |
| Diagnostics | Arrive for the edited file and for every file whose diagnostics depend on it: renaming an attribute of an entity reports the forms and views that still use the old name |
| Completion | Where a reference is expected: entities, attributes, relationships, option sets and their values, forms and views, kinds of control |
| Navigation | From a reference to what it names and from a component instance to everything that uses it, across solutions and into reference solutions |
| Hover | The effective value and the solution layer it comes from |
| Workspace edits | Offered where they apply; return text edits for the editor to apply |
| Rename | Follows the dependency graph |

### Metadata API

The metadata API package answers requests in the shapes of Dataverse's Web API from the effective metadata. It maps a
request to a response; a local process, a web service or a web worker in a browser supplies the transport.

| Area | Content |
|---|---|
| Metadata | `EntityDefinitions` with attributes, alternate keys and relationships, `RelationshipDefinitions`, `GlobalOptionSetDefinitions`, with Dataverse's property names, derived metadata classes such as the subclasses of `AttributeMetadata`, and query options |
| Component instance records | The records of the entities whose records are component instances, such as `systemform`, `savedquery`, `appmodule`, `sitemap`, `webresource`, with the attributes that calling programs read. The data API serves them, projected from the effective metadata |
| Metadata versions | A metadata version stamp on every answer, and "what changed since" |

### Solution messages

The API package for solution messages answers Dataverse's messages for the life of a solution by applying solution
operations to the state of an environment:

- import, as an install, an update or a holding solution
- staging of a solution with `StageSolution`, to learn what it contains and what it is missing
- upgrade, in one step or as an import as a holding solution followed by `DeleteAndPromote`
- uninstall
- export of an unmanaged solution, as managed or unmanaged, written by the solution zip format
- publishing of customizations
- the dependency queries

A message is a name, its parameters and its response, independent of the wire protocol. A process host binds the
messages to whatever protocol its callers speak. Dataverse offers each of these messages through its SOAP organization
service and through its Web API, and Dataverse's own .NET SDK client uses the organization service, so a process host
that wants existing tools to work needs both.

- DO return results in Dataverse's shapes: an import job with a result for every component instance, the records
  of solutions and their component instances, and the history of solution operations
- DO refuse for the same causes as Dataverse: a missing dependency, a lower solution version than the one installed, a
  component instance that something else depends on
- DO use Dataverse's error code where Dataverse documents one
- DO process a PD package as a sequence of these messages in the order it states, each with the decision an environment
  makes about solution versions already installed

Together with the metadata API, these messages are what a local stand-in for an environment needs from the kernel: a
process that takes a solution the way an environment does and reports the resulting metadata. A data API over a
database provisioned from the change feed completes the local stand-in for tests. The process, its wire protocols,
sign-in and the database belong to the backend, outside this repository.

### Workload contract

An API package produces the workload contract of one workload for one resolution context, for any channel to present
([workloads](architecture.md#workloads)).

| Consumer | Receives |
|---|---|
| Graphical front end | The workload contract with layout, served through the metadata API and the data API |
| Conversation or agent | Entities as resources, views as queries, forms as the attributes a create or an update takes, and commands as tools, each with a JSON schema derived from the metadata. An agent works in an app module as a person does, without a browser |
| Any other calling program | The same metadata through the metadata API and the data API, so a front end written from scratch gets the same workload |

A server that agents connect to, the data API and the code that enforces the business rules belong to the backend. They
read the same workload contract, so a business rule cannot hold on one channel and not on another.

### Command line and build

A command line loads a workspace, runs workspace edits and validation rules, and prints diagnostics. A build does the
same for one project and its dependencies; its build integration knows how references to projects and nupkgs resolve.
Both are in other repositories.

## Metadata snapshots

Parsing source files is the slowest step and is not needed to answer a query. A metadata snapshot stores
effective metadata, or the contributions of one solution, so that they load without the parser of the format they were
read from.

- DO store component instances independently and address them by content, so that unchanged component instances are
  shared between metadata versions and cached indefinitely
- DO include an index of component instances by component type, by entity and by app module, so that a program that
  reads the metadata snapshot fetches only what it needs
- DO tolerate additions to the metadata snapshot format that a reader does not know
- DO describe a metadata snapshot by a manifest that lists each component instance with its component type, identity,
  content hash and size
- DO address a metadata snapshot by metadata version, so that a program that reads it caches it as immutable
- DO let a program that reads a metadata snapshot fetch the manifest, then only the indexes and component instances it
  needs, and start before the whole metadata snapshot has arrived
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

Behavior of Dataverse that is neither documented nor assumed here.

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
- With its localize option SolutionPackager also writes the labels of every language to RESX files, while the XML files
  keep them inline
- An import creates a missing base language label from the first label available
- An import drops labels in languages the target environment does not have

The XML elements that hold labels differ between component types in the SolutionPackager format:

| Pattern | XML elements | Used by |
|---|---|---|
| Pascal case | `<LocalizedNames>/<LocalizedName>` | entities, solutions, publishers, app modules |
| Lower case | `<labels>/<label>` | form tabs, sections and cells; options of option sets |
| Lower case | `<displaynames>/<displayname>` | attributes, display names of option sets |
| Titles | `<Titles>/<Title LCID="" Title="">` | sitemap groups |

### Configured component types

- Component types with fixed component type codes have handling of their own in Dataverse
- Configured component types are registered at run time, and their component type codes differ between environments
- A configured component type is identified by name, never by component type code
- One generic mechanism serializes the component instances of every configured component type for source control
