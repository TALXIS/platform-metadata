# Component types

A [solution](../../platform/glossary.md#solutions-and-metadata) is what Dataverse deploys: a set of entities, attributes, forms,
views, app modules and other things. Each kind of thing is a component type. Each thing in a solution is a
component instance of one component type. The kernel, the C# library in this repository, must handle every
component type, including new ones that a solution defines for itself.

## Example

Contoso builds a support desk. Its base solution defines a new kind of thing, a checklist, as a
configured component type. The support desk solution depends on the base solution and contains these
component instances:

| Component instance | Its component type | Where the kernel learns about the component type |
|---|---|---|
| The entity `contoso_ticket` | Entity | Built into the kernel |
| The attribute `contoso_priority` of tickets | Attribute, a [subcomponent](../../platform/glossary.md#solutions-and-metadata) of an entity | Built into the kernel |
| The main form of tickets | Form | Built into the kernel |
| The checklist "Ticket triage", a record of the entity `contoso_checklist` | Checklist, configured | From the base solution, which defines it |

The checklist is a component instance because a solution can include and deploy it, and several solutions can change it,
as with a form. The tab "Details" of the main form is not: it is a part of the form with no id of its own, a
[component element](component-elements.md).

## How it works

### What a component type definition says

Every component type has a component type definition: data that tells the kernel how to handle its component instances.
It says:

- the name of the component type, and its parent component type if it has one, as entity is for attribute;
- how a component instance is identified;
- the properties of a component instance, and which of them point at other component instances, which are then its
  dependencies;
- whether, when several solutions change one component instance, the top [solution layer](../../platform/glossary.md#layers) wins
  or all the changes are merged ([Merging](../layering/merging.md));
- whether an import with the option Overwrite Customizations, which discards changes made directly in an environment,
  replaces its component instances;
- how its component instances are stored in each file format, such as the unpacked source files of SolutionPackager.

### Built-in and configured component types

Two questions sort every component type: who defines it, and whether it has a C# class of its own.

| | A C# class of its own | The general class |
|---|---|---|
| Built-in: the kernel defines it, in C# code in the component type's folder | Component types that many others depend on, or whose solution layers are merged: entity, attribute, form, view, sitemap, app module | Every other component type that Dataverse defines, such as a duplicate detection rule |
| Configured: a solution defines it | Never | Always |

A configured component type is, in Dataverse, an entity whose records can be included in solutions. A
`solutioncomponentconfiguration` record makes that entity a component type. The kernel reads both from wherever the
solution comes from: source files, a solution zip, a solution nupkg or an environment. Nobody writes C# for it.

A class of its own derives from the general class and owns the lifecycle of its component instances: how they are
created, checked, merged and deleted, and what they depend on. The general class reads any component instance by its
component type definition: its values are the attributes of the component type's entity.

### One folder for each built-in component type

Everything about one built-in component type is in one folder of the code: its component type definition, its class, its
merging code and its validation rules. Each folder has one reason to change, so a change to forms cannot break views.
The list of all built-in component types is assembled from the folders when the kernel is built, so nobody edits a list
by hand.

### The component type registry

Each workspace keeps a component type registry: the list of component types it knows, built-in and configured, with
their component type definitions. Two workspaces can know different configured component types, because their solutions
differ.

## Rules

- <a id="ct-1"></a>CT-1 DO identify a component type by its name. Dataverse gives a configured component type a
  different code in each environment
- <a id="ct-2"></a>CT-2 DO NOT use a component type code outside the Dataverse
  [runtime profile](../../platform/glossary.md#solutions-and-metadata). The code is a fact about Dataverse, while the rest of the
  metadata is the same on every runtime
- <a id="ct-3"></a>CT-3 DO take component type definitions from the whole workspace, dependencies included. A
  configured component type is usually defined in another solution than its component instances
- <a id="ct-4"></a>CT-4 DO write readers, validation rules, workspace edits and queries against the C# classes of
  component instances, not against XML or files. They then work for every file format
- <a id="ct-5"></a>CT-5 DO give a class of its own only to a built-in component type that many others depend on, or
  whose solution layers are merged. Every other component type works through the general class
- <a id="ct-6"></a>CT-6 DO keep a value that a C# class does not know, such as a property Dataverse added after the
  class was written, and report it as a diagnostic. The general class reads it by its attribute name, so nothing is
  lost, and the diagnostic tells us to update the class
- <a id="ct-7"></a>CT-7 DO NOT branch on the component type outside its own class or the code of one file format, as a
  `switch` over component types does. Adding a component type would then change code everywhere
- <a id="ct-8"></a>CT-8 DO keep everything about one built-in component type in its folder, so that adding or changing
  it changes no other folder
- <a id="ct-9"></a>CT-9 DO pass the component type registry of a workspace as an argument, never through a static field.
  Two workspaces in one process can know different configured component types
- <a id="ct-10"></a>CT-10 DO introduce a new concept as a configured component type, not a built-in one. The solution
  still imports into Dataverse, where its component instances are plain records
- <a id="ct-11"></a>CT-11 DO support creating the component instances of every component type the kernel reads.
  Otherwise a person or an AI agent could read a solution but not change it
- <a id="ct-12"></a>CT-12 DO delete the subcomponents of a component instance with it, so that no attribute outlives its
  entity
- <a id="ct-13"></a>CT-13 DO merge the solution layers of a component instance as its component type definition says.
  Dataverse merges app modules, forms and sitemaps and lets the top solution layer win for every other component type
  (T07), and the kernel must match it
- <a id="ct-14"></a>CT-14 DO treat a [composite definition](../../platform/glossary.md#user-interface), such as the
  composite definition of a map control, as a component instance of a configured component type that its front end ships
  in a solution. The kernel then checks and merges it like a form, and needs no change for a new kind of control

## How Dataverse does it

Evidence is documentation (Microsoft Learn), observed (a recording from an environment) or assumed (not yet shown; a
recording must confirm it before much code depends on it).

| Id | Behavior | Evidence |
|---|---|---|
| T01 | Every component type has a number, its component type code, in the `componenttype` choice of `solutioncomponent`. Built-in codes are fixed, for example 1 entity, 2 attribute, 26 view (`savedquery`), 60 form (`systemform`), 66 code component (`customcontrol`) and 91 plug-in assembly | Documentation: [solutioncomponent](https://learn.microsoft.com/power-apps/developer/data-platform/reference/entities/solutioncomponent) |
| T02 | A solution names a configured component type by its name. The environment assigns it a component type code when it is registered, so the code differs between environments | Assumed |
| T03 | The top solution layer of a component instance of a configured component type wins | Assumed |
| T04 | A component instance of a configured component type is identified by an alternate key of its entity, or by its primary key where the entity has none | Assumed |
| T05 | A `solutioncomponentconfiguration` record makes an entity a configured component type. It points at the entity and says whether its component instances are stored as XML or JSON | Documentation: [solutioncomponentconfiguration](https://learn.microsoft.com/power-apps/developer/data-platform/reference/entities/solutioncomponentconfiguration) |
| T06 | A configured component type has no XML schema. Stored as XML, its root XML element is named after its entity, and the child XML elements after that entity's attributes | Assumed |
| T07 | App modules, forms and sitemaps merge the changes of every solution layer. Every other component type takes its top solution layer | Documentation: [solution layers](https://learn.microsoft.com/power-platform/alm/solution-layers-alm#merge-behavior) |
| T08 | Overwrite Customizations does not apply to forms: an imported form is merged with the solution layers it has | Documentation: [how managed solutions are merged](https://learn.microsoft.com/power-platform/alm/how-managed-solutions-merged#merge-form-customizations) |

## Acceptance

- A configured component type with no C# class in this repository is read, checked against its
  component type definition, merged, written, and answered through the [metadata API](../serving/metadata-api.md)
- A configured component type whose component type definition comes from a dependency is read, checked and written
- Two workspaces whose solutions define different configured component types load side by side in one process, and each
  knows only its own
- Adding a built-in component type changes no file outside its folder

## Related

- [Component instances](component-instances.md): values, subcomponents and where a component instance came from
- [Component elements](component-elements.md): the parts of a component instance that have no id of their own
- [Merging](../layering/merging.md): top wins and merged solution layers
- [Extensions](../structure/extensions.md): how another library adds component types
- [Formats](../loading-and-saving/formats.md): how component instances are stored in each file format
- [Composite definitions](https://github.com/TALXIS/base-controls/blob/master/docs/design/rendering/composite-definitions.md)
  in the frontend: the configured component types it ships
