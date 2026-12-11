# Glossary

The terms of the documents and of the code of this repository, of [TALXIS/backend](https://github.com/TALXIS/backend)
and of [TALXIS/base-controls](https://github.com/TALXIS/base-controls). One term, one meaning, one identifier.

- DO use a term in the sense given here, and its full form where a shorter one could be read two ways
- DO use the names of Dataverse's SDK and Web API: entity, attribute, record, option set. The names Dataverse's UI has
  used since 2020 (table, column, row, choice) are not used for these concepts
- DO name code after the term. The column "In code" gives the identifier or its stem
- DO add a term here before using a new word for a concept that already has one
- DO keep to the last two tables of this document. In the kernel, `dotnet build` enforces them: the analyzer in
  `eng/Analyzers` reports a type name that breaks them (TXA001) and a word in a document that breaks them (TXA003)

## Solutions and metadata

| Term | Meaning | In code | Not to be confused with |
|---|---|---|---|
| Solution | A versioned set of component instances of one publisher, the unit Dataverse imports into an environment | `Solution` | A workload, a solution zip |
| Component type | A kind of thing a solution contains: entity, attribute, form, view, app module, security role, or a configured component type | `ComponentType` as a prefix: `ComponentTypeDefinition`, `ComponentTypeCode` | A component instance |
| Component type code | Dataverse's number for a component type, as in `solutioncomponent.componenttype`. It belongs to the Dataverse runtime profile | `ComponentTypeCode` | |
| Component type definition | The data that describes a component type: its name, its parent component type, how its component instances are identified, the properties they have, its layer merge behavior and how its component instances are stored | `ComponentTypeDefinition` | A composite definition |
| Built-in component type | A component type whose component type definition ships with the kernel, such as entity, form or app module | | A configured component type |
| Configured component type | A component type that a component type definition in solution metadata adds, as a record of Dataverse's `solutioncomponentconfiguration` does. The record may come from a project's source files or from an environment | | A built-in component type |
| Meta model | The component types the kernel works with, built-in and configured, and their component type definitions | | A data model |
| Component instance | One instance of a component type in a solution: one form, one entity. Dataverse stores it as a `solutioncomponent`. In prose never shortened to "component" | `Component` as a prefix, as in Dataverse's `solutioncomponent` and `msdyn_componentlayer`: `ComponentIdentity`, `ComponentLayer`, `ComponentState` | A UI component, a component type |
| Identity key | The XML attribute that identifies a component element within its component instance, such as `id` of a form tab | | An alternate key |
| Component instance id | The value that identifies a component instance within its component type, as `solutioncomponent.objectid` does | `ComponentId` | An alternate key |
| Root component | A component instance that a solution's manifest lists as included, with or without its subcomponents | `RootComponent` | |
| Subcomponent | A component instance that belongs to another and has a component instance id of its own, so a solution can include it without its parent: an attribute, a relationship or an alternate key of an entity | `Subcomponent` | A component element |
| Component element | A piece of a component instance without a component instance id of its own: a tab, a section or a cell of a form; an area, a group or a subarea of a sitemap. An identity key names it within its component instance | `ComponentElement` | A subcomponent, a UI part, an XML element |
| Solution version | The four-part version of a solution, in its manifest | | A metadata version, a package version |
| Effective metadata | The metadata that results when the solution layers of every component instance in a workspace or an environment are resolved | `EffectiveMetadata` | |
| Deployed metadata | Effective metadata without user layers, the same for everyone | | |
| Metadata version | One published state of the effective metadata. Every change publishes a new one | | A solution version, a package version |
| Metadata delta | The component instances added, changed or removed between two metadata versions | `MetadataDelta` | An OData change set |
| Metadata snapshot | The effective metadata of one metadata version, stored so that it loads fast | `MetadataSnapshot` | An environment snapshot |
| Workspace | The source of a workload: the solutions a repository builds, loaded together with the solutions they depend on | `Workspace` | A workload, an environment |
| Workspace edit | One named change to a workspace, such as adding an attribute, that the kernel performs and writes back to the source files. The command line offers them as `txc workspace` commands | | A solution operation |
| Solution operation | Import, upgrade, update, stage for upgrade, patch, uninstall or export of a solution in an environment | | A workspace edit |
| Metadata source | A loader of metadata into a workspace: a folder, a solution zip, a solution nupkg, a live environment | `…Source` | Source files |
| Format | A file layout that metadata is read from and written to, such as the SolutionPackager folder | `…Format` | |
| Runtime profile | The facts that belong to one runtime rather than to the meta model: component type codes, system entities and attributes, a base language. The Dataverse runtime profile is a nupkg of the kernel | `TALXIS.Platform.Metadata.Dataverse` | A protocol binding, a control binding, a connection profile of the command line |
| Diagnostic | A problem the kernel reports, with a code, a severity, the component instance it concerns and a position in a file | `Diagnostic` | |
| Validation rule | A check the kernel runs. Its diagnostics have the prefix `TXM` | | A business rule, a lint rule |
| Data model | The entities, attributes and relationships of a workload | | A database schema, an XML or JSON schema, the meta model |

## Dataverse names

These follow Dataverse's SDK and Web API.

| Term | Meaning | In code | Dataverse's UI says |
|---|---|---|---|
| Entity | A kind of record, with its metadata | `EntityMetadata` | Table |
| Attribute | One property of an entity. Alone, always this: an attribute of an XML element is an XML attribute | `AttributeMetadata` | Column |
| Attribute type | The kind of an attribute: string, lookup, option set and others | `AttributeTypeCode` | Data type |
| Logical name, schema name, display name | The names of an entity or an attribute: lowercase for the APIs, Pascal case for code, localized for people | `LogicalName`, `SchemaName`, `DisplayName` | |
| Record | One instance of an entity, with its values | C# `Entity`, as in the SDK; TypeScript `IRecord` | Row |
| Primary key | The attribute whose GUID identifies a record of an entity | `PrimaryIdAttribute` | |
| Record owner | The user or team in a record's `ownerid` | `OwnerId` | Owner |
| Option set | A set of options, global or local to one attribute | `OptionSetMetadata` | Choice |
| Relationship | A one-to-many or many-to-many link between two entities | `RelationshipMetadata` | |
| Intersect entity | The entity that holds the records of a many-to-many relationship | | |
| Alternate key | Attributes whose values identify a record | `EntityKeyMetadata` | Key |
| Managed property | A property of a component instance that its publisher allows or forbids others to change | | Managed properties |
| Field security | Which callers may read or change an attribute, by field security profile | `FieldSecurityProfile`, `FieldPermission` | Column security |
| Client API | The object model that the reference platform's UI gives scripts and code components, such as `Xrm` and `formContext` | | |

Table, column and row mean the storage of one database engine in the backend: database table, database column, database
row.

## Layers

Dataverse names a solution layer by how it was imported: managed or unmanaged. The terms below name a layer by whose
it is, seen from the environment owner. In the order they stack:

| Term | Meaning | In code | Not to be confused with |
|---|---|---|---|
| Solution layer | One solution's content for one component instance. Solution layers stack in import order | `ComponentLayer`, `SolutionLayer` | A tier |
| System layer | The lowest solution layer: what the runtime builds in, such as Dataverse's system solution with its system entities | `SystemLayer` | |
| Vendor layer | A solution layer from someone other than the environment owner: a first-party product of Microsoft, such as Dynamics 365 Sales, or the product of an independent software vendor | `VendorLayer` | A publisher, which every solution has |
| Customer layer | A solution layer of the environment owner's workloads, managed or unmanaged | `CustomerLayer` | A Customer attribute |
| User layer | A layer above the solution layers, owned by a user or a team, as Dataverse's user-owned `userquery` and `userform` records are. It is data, not a solution | `UserLayer` | |
| Managed layer, unmanaged layer, active layer | Dataverse's kinds of solution layer: how a layer was imported, not whose it is. The active layer is the top one | | A vendor layer, a customer layer |
| Layer merge behavior | How the solution layers of one component instance combine, decided by its component type: the top solution layer wins, or the solution layers are merged | `LayerMergeBehavior` | |

## Workloads and apps

| Term | Meaning | In code | Not to be confused with |
|---|---|---|---|
| Workload | The metadata and the code in one repository, deployed to environments together: entities and attributes, server logic, the frontend, app modules, code apps, automations, reports, agents. In Dataverse terms, a set of solutions and what is deployed beside them | | A workspace, an environment |
| App module | One `appmodule` with its sitemap, which Dataverse's UI calls a model-driven app | `AppModule` | A code app |
| Code app | An app built in code that renders its own pages with the UI components of the frontend, as Power Apps code apps are built | `CodeApp` | An app module |
| Workload contract | What a caller may do in a workload, described so that any channel can present it | | |
| Channel | A way a workload is used: a graphical front end, a conversation, an API, an agent | | A surface of a UI component |
| Runtime | What a workload is deployed to and does not modify. The TALXIS runtime is the backend and the frontend together; Dataverse with its own UI is another. Nothing smaller is called a runtime | | The .NET runtime, a controller |
| Backend, frontend | The two halves of the TALXIS runtime, each a repository. Written as one word | | "back end", "front end", written as two words, mean any server side and any UI |
| Reference platform | Microsoft Dataverse with its own UI, which the TALXIS runtime is compatible with | | |

## Environments

These follow the Power Platform admin center.

| Term | Meaning | In code | Not to be confused with |
|---|---|---|---|
| Environment | One instance of a runtime, with its data and its deployed metadata: a Dataverse environment, a TALXIS environment, a local environment | | A workspace, a runtime |
| Environment owner | The organization whose workloads an environment runs. Its solution layers are customer layers | | A record owner |
| Environment set | The environments one workload is deployed to, one for each deployment stage | | An environment group |
| Deployment stage | One step of an environment set, such as development, test, pre-production or production | | A pipeline stage, stage for upgrade |
| Environment group | Environments governed together by the same environment group rules | | An environment set |
| Environment group rule | A setting that an environment group enforces on each of its environments | | A validation rule |

## Behind the APIs

| Term | Meaning | In code | Not to be confused with |
|---|---|---|---|
| Data API | The Web API and the organization service over records. Forms, views and other component instances are read here as records of their entities, projected from the effective metadata | | The metadata API |
| Metadata API | The requests about entities, attributes, relationships and option sets, such as `EntityDefinitions` | | The data API |
| API package | A nupkg of the kernel with the shapes of one API: the metadata API, the solution messages or the workload contract. No process, no transport | `…Protocols.…` | A protocol binding |
| Protocol binding | A nupkg of the backend that receives requests in one protocol and turns them into messages: the Web API, the organization service, an in-process call, the agent server | `…Binding` | An API package, a control binding |
| Query model | A representation of a query that no notation dictates, which FetchXML and OData queries are parsed into. The backend plans queries in the query model of the kernel's query library; the frontend's data tier has its own | | A data model |
| Message | One request in the backend's pipeline, with its name, parameters and caller | | |
| Pipeline stage | One step of a message: PreValidation, PreOperation, MainOperation, PostOperation, and the authorization between the first two | | |
| OData change set | The requests of a `$batch` that succeed or fail together | | A metadata delta |
| Entity provider | What answers for the records of one entity in the backend: the database, a projection from the effective metadata, computation, or a remote service | `…EntityProvider` | A data provider |
| Database table, column, row | The storage of one engine, provisioned from the data model | | An entity, an attribute, a record |
| Database schema | The database tables and indexes in one engine | | A data model |
| Environment snapshot | A saved copy of one local environment: its solutions and their solution layers, its database and its files | | A metadata snapshot |

## User interface

| Term | Meaning | In code | Not to be confused with |
|---|---|---|---|
| UI component | A React component of the frontend | | A component instance |
| Control | A UI component that can be bound to an attribute or a dataset, and shipped so that a host can load it | | |
| Code component | A control built on the component framework of the reference platform (PCF). The code component contract is its lifecycle, manifest and context | | |
| Control binding | Where a form, a view or a page names a control and the attribute or dataset it shows: the `<control>` XML element of FormXml, for example | | A protocol binding |
| Parameter binding | One parameter of a control binding: a static value, or an attribute it is bound to | `IParameterBinding` | |
| Field control | A control for one attribute | | |
| Field | One attribute of one record in the frontend: its value, whether it is visible, disabled or required, and its validation | `IField` | |
| Composite | A UI component made of others: a form, a grid, a gantt, a map | | |
| Composite definition | The data that configures a composite: its structure, its switches (options that turn behavior on or off), the entities, attributes and views it shows, and the names of the code it uses. It has a JSON schema. It is carried by a component instance of the reference platform such as a form, by the parameters of a control binding, or by a component instance of a configured component type | `I<Composite>Definition` | A component type definition |
| Strict mode, free mode | The two ways a composite is used: the strict mode takes a composite definition and nothing else; the free mode exposes the UI components the composite is made of, for code to compose | | A tier |
| UI part | A named piece of a composite that a caller can replace | `parts` | A component element |
| Data provider | What reads and writes records for the frontend over one protocol, such as the Web API, or from one data source | `…Provider` | An entity provider |
| Metadata provider | What reads metadata for the frontend | `IMetadataProvider` | |
| Form column, form row | A column or a row of a form's layout | | A database column, a record |
| Host | The web page a UI component runs in, and the services it gives the UI component: the first-party host, the TALXIS host, a local host | | A process host |
| Process host | A process that runs the kernel or the backend: the command line, the build, an editor, a server | | A host |
| Control page | A control shown as a whole page | | A custom page, which in Dataverse is a canvas page |
| Controller | The object that holds the state and the lifecycle of one control | `Controller`, `I<Composite>Controller`, `useController`, replacing `Runtime` | A runtime |
| Extension model | How code extends one control: its controller, modules, UI parts, services, hooks, slots, surfaces and adapters | | The levels of extension, from metadata to a code app |
| Lint rule | A rule that runs on code using the frontend. Its diagnostics have the prefix `TXF` | | A validation rule |

## Code structure

| Term | Meaning | In code | Not to be confused with |
|---|---|---|---|
| Tier | A level of a repository's structure that may use the tiers below it and none above | | A solution layer |
| Solution zip | The zip file of a solution, which Dataverse imports | | A solution nupkg |
| Nupkg | A NuGet package, the `.nupkg` file | `NuPkg` | A solution zip, a PD package |
| Solution nupkg | A nupkg that carries one solution zip, built by the build SDK | | A solution zip |
| npm package | A package of the npm registry | `NpmPackage` | |
| Package version | The version of a nupkg or an npm package | | A solution version |
| XML element, XML attribute | The parts of an XML document such as FormXml. Always written in full | | A component element, an attribute |
| Consumer | A program that uses a nupkg of the kernel or the backend, or the npm package of the frontend: the command line, the build SDK, the backend, a code app | | |
| PD package | A package for Dataverse's Package Deployer, with solution zips and data | `PdPackage` | A nupkg |
| Data package | The data files of Dataverse's Configuration Migration tool | `CmtPackage` | |
| Core package, format package, source package, API package, rules package, storage package, compatibility package | The nupkgs of the kernel and the backend, each named after what it holds | | |

## Words never used alone

Checked by the kernel's analyzer in the documents and in type names. A word is accepted only inside one of the phrases
or identifiers listed. Plurals and possessives count. A row with no identifiers holds for prose only.

| Word | Allowed only as | In code, allowed only as |
|---|---|---|
| component | component type, component instance, component element, UI component, code component, React component, root component, component framework | |
| definition | component type definition, composite definition, flow definition, entity definition, attribute definition | `ComponentTypeDefinition`, `CompositeDefinition`, `FlowDefinition`, `ElementDefinition`, `AttributeDefinition` |
| binding | protocol binding, control binding, parameter binding, step binding | `ProtocolBinding`, `ControlBinding`, `ParameterBinding`, `StepBinding` |
| layer | solution layer, system layer, vendor layer, customer layer, user layer, managed layer, unmanaged layer, active layer, layer merge behavior | `ComponentLayer`, `SolutionLayer`, `SystemLayer`, `VendorLayer`, `CustomerLayer`, `UserLayer`, `LayerStack`, `LayerMergeBehavior` |
| merge behavior | layer merge behavior | `LayerMergeBehavior` |
| system | system layer, system solution, system entity, system attribute, system user, system administrator, system customizer, design system, file system, operating system, type system | |
| app | app module, code app, canvas app, Power Apps | `AppModule`, `CodeApp`, `CanvasApp` |
| application | application user, application lifecycle management | `ApplicationUser` |
| model | data model, meta model, query model, extension model, AI model, language model | `DataModel`, `MetaModel`, `QueryModel` |
| type | component type, attribute type, C# type, TypeScript type | |
| element | component element, XML element, HTML element | |
| key | alternate key, primary key, foreign key, identity key, export key, API key | |
| version | solution version, metadata version, package version | |
| stage | pipeline stage, deployment stage, stage for upgrade | |
| owner | record owner, environment owner | |
| snapshot | metadata snapshot, environment snapshot | `MetadataSnapshot`, `EnvironmentSnapshot` |
| change set | OData change set | |
| provider | data provider, metadata provider, entity provider, identity provider, storage provider | `DataProvider`, `MetadataProvider`, `EntityProvider`, `IdentityProvider`, `StorageProvider` |
| package | PD package, npm package, package version, data package, core package, format package, source package, API package, rules package, storage package, compatibility package, generator package, Package Deployer, package manager | `PdPackage`, `CmtPackage`, `NpmPackage` |

## Words not used

| Word | Write instead | Except in |
|---|---|---|
| solution component | component instance | |
| declared component type | configured component type | |
| object id | component instance id | |
| model-driven app | app module | |
| intersect table | intersect entity | |
| virtual table | virtual entity | |
| choice column | option set attribute | |
| lookup column | lookup attribute | |
| tables and columns | entities and attributes | |
| form control | control binding | |
| protocol package | API package | |
| system metadata | deployed metadata | |
| effective state | effective metadata | |
| packed solution | solution zip | |
| packaged solution | solution nupkg | |
| solution package | solution zip, or solution nupkg for a nupkg | |
| deployment package | PD package | |
| NuGet package | nupkg | |
| runtime architecture | effective metadata | |
| data layer | data tier | |
| widget | composite | |
