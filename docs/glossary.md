# Glossary

The terms used in the documents of this repository, of [TALXIS/backend](https://github.com/TALXIS/backend) and of
[TALXIS/base-controls](https://github.com/TALXIS/base-controls). One term, one meaning. Where Dataverse has a name for
a concept, the documents use it.

- DO use a term from this table in the sense it gives, and the full term where a shorter one could be read two ways
- DO add a term here before using a new word for a concept that already has one
- DO NOT write "component" on its own. It is always a component type, a component instance, a UI component or a
  code component

## Solutions and metadata

| Term | Meaning | Not to be confused with |
|---|---|---|
| Component type | A kind of thing a solution contains: table, column, form, view, app, security role, or a type declared as data. Each has a type definition | A component instance |
| Component instance | One instance of a component type in a solution: one form, one table. Dataverse calls it a solution component. Never shortened to "component" | A UI component, a component type |
| Part | A component instance whose component type has a parent type, such as a tab, a section or a cell of a form. It has no solution identity of its own | A tier, a repository |
| Type definition | The data that describes a component type: its name, parent type, identity, properties, how it merges and how it is stored | A composite definition |
| Declared component type | A component type described by a type definition in solution metadata rather than built into the kernel | |
| Solution layer | One solution's contribution to a component instance, in import order: system, managed, unmanaged | A tier |
| Scoped layer | A layer above the solution layers for a group or one person. A personal layer is the scoped layer of one person | |
| Effective metadata | What the component instances of all loaded solutions amount to once layered | |
| Solution operation | Import, upgrade, update, stage, patch, uninstall, export | A model operation |
| Model operation | One edit to the model, such as adding a column, that the kernel performs and writes back | |
| Source | A loader of metadata into the model: a folder, a zip, a package, a live environment | Source files, evidence |
| Format | A file layout the model is read from and written to, such as the SolutionPackager folder | |
| Runtime profile | The facts that belong to one runtime rather than to the model: type codes, system tables and columns, a base language. The Dataverse runtime profile is a package of the kernel | A protocol binding, a control binding |
| Data model | The tables, columns and relationships of a system | A database schema, an XML or JSON schema |

## Applications

| Term | Meaning | Not to be confused with |
|---|---|---|
| Application | The metadata and the code in one repository, deployed to a runtime. In Dataverse terms, a set of solutions | An app |
| App | A model-driven app: one `appmodule` with its sitemap | An application |
| Custom application | An application that renders its own pages with code instead of an app | |
| Runtime | What an application is deployed to and does not modify. The TALXIS runtime is the backend and the frontend together; Dataverse with its own UI is another. Nothing smaller is called a runtime | The .NET runtime, a controller |
| Backend, frontend | The two halves of the TALXIS runtime, each a repository. Written as one word | "back end", "front end", written as two words, mean any server side and any UI |
| Reference platform | Microsoft Dataverse with its model-driven apps, which the TALXIS runtime is compatible with | |

## Behind the APIs

| Term | Meaning | Not to be confused with |
|---|---|---|
| Data API | The Web API and the organization service over rows of tables. Forms, views and other component instances are served here as rows of their tables, projected from the effective metadata | The metadata API |
| Metadata API | The requests about tables, columns, relationships and choices, such as `EntityDefinitions` | The data API |
| API package | A package of the kernel with the shapes of one API: the metadata API package, the solution messages package, the application contract package. No process, no transport | A protocol binding |
| Protocol binding | A package of the backend that receives requests in one protocol and turns them into messages: the Web API, the organization service, an in-process call, the agent server | An API package, a control binding |
| Message | One request in the backend's pipeline, with its name, parameters and caller | |
| Row, column, table | Dataverse's names for data, used everywhere except in API names that still say record, attribute or entity | |
| Record | The frontend's object for one row in memory, with its values and their state | A row in storage |
| Database schema | The tables and indexes in one storage engine, provisioned from the data model | A data model |

## User interface

| Term | Meaning | Not to be confused with |
|---|---|---|
| UI component | A React component of the frontend | A component instance |
| Control | A UI component that can be bound to a column or a dataset, and shipped so that a host can load it | |
| Code component | A control built on the component framework of the reference platform (PCF). The code component contract is its lifecycle, manifest and context | |
| Control binding | Where a form, a view or a page names a control and the column or dataset it shows: the `<control>` element of FormXml, for example | A protocol binding |
| Field control | A control for one column | |
| Composite | A UI component made of others: a form, a grid, a gantt, a map | |
| Composite definition | The data that configures a composite: its columns, its layout, the names of the code it uses. It has a JSON schema. It is carried by a component instance of the reference platform such as a form, by the parameters of a control binding, or by a component instance of a declared component type | A type definition |
| Strict mode, free mode | The two ways a composite is used: strict takes a composite definition and switches, free exposes the UI components it is made of | A tier |
| Form column | A column of a form's layout | A table column |
| Host | The page a UI component runs in, and the services it gives it: the first-party host, the TALXIS host, a local host | A process host |
| Process host | A process that runs the kernel or the backend: the command line, the build, an editor, a server | A host |
| Control page | A control shown as a whole page | A custom page, which in Dataverse is a canvas page |
| Controller | The object that holds the state and the lifecycle of one control | A runtime |

## Code structure

| Term | Meaning | Not to be confused with |
|---|---|---|
| Tier | A level of a repository's structure that may use the tiers below it and none above | A solution layer |
| Package | A NuGet or npm package | A solution package |
| Solution package | A packed solution, the zip that Dataverse imports | A package |
