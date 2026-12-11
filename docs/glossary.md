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
| Component type | A kind of thing a solution contains: entity, attribute, form, view, app, security role, or a type declared as data | `ComponentType` as a prefix: `ComponentTypeDefinition`, `ComponentTypeCode` | A component instance |
| Component type code | Dataverse's number for a component type, as in `solutioncomponent.componenttype`. It belongs to the Dataverse runtime profile | `ComponentTypeCode` | |
| Component instance | One instance of a component type in a solution: one form, one entity. Dataverse stores it as a `solutioncomponent`. In prose never shortened to "component" | `Component` as a prefix, as in Dataverse's `solutioncomponent` and `msdyn_componentlayer`: `ComponentIdentity`, `ComponentLayer`, `ComponentState` | A UI component, a component type |
| Root component | A component instance that a solution's manifest lists as included, with or without its subcomponents | `RootComponent` | |
| Subcomponent | A component instance that belongs to another and has solution identity of its own: an attribute, a relationship or an alternate key of an entity | `Subcomponent` | A part |
| Part | A piece of a component instance without solution identity of its own: a tab, a section or a cell of a form | `ComponentPart` | A subcomponent, a UI part, a tier |
| Type definition | The data that describes a component type: its name, parent type, identity, properties, merge behavior and storage | `ComponentTypeDefinition` | A composite definition |
| Declared component type | A component type described by a type definition in solution metadata, as Dataverse's `solutioncomponentconfiguration` does, rather than built into the kernel | | |
| Object id | The value that identifies a component instance within its component type, as `solutioncomponent.objectid` does | `ObjectId` | An alternate key |
| Solution layer | One solution's content for one component instance, in import order: system, managed, unmanaged | `ComponentLayer` | A tier |
| Scoped layer | A layer above the solution layers for a group or for one person. A personal layer is the scoped layer of one person | `ScopedLayer` | |
| Merge behavior | How the solution layers of a component type combine: top wins, or merged | `MergeBehavior` | |
| Effective metadata | What the component instances of all loaded solutions amount to once layered | `EffectiveMetadata` | |
| Deployed metadata | Effective metadata without scoped layers, the same for everyone | | |
| Metadata delta | The component instances added, changed or removed between two versions of the effective metadata | `MetadataDelta` | An OData change set |
| Metadata snapshot | The effective metadata of one version, stored so that it loads fast | `MetadataSnapshot` | An environment snapshot |
| Workspace | The solutions a repository builds, loaded together with the solutions they depend on | `Workspace` | |
| Source | A loader of metadata into a workspace: a folder, a solution zip, a solution nupkg, a live environment | `…Source` | Source files |
| Format | A file layout the model is read from and written to, such as the SolutionPackager folder | `…Format` | |
| Runtime profile | The facts that belong to one runtime rather than to the model: component type codes, system entities and attributes, a base language. The Dataverse runtime profile is a nupkg of the kernel | `TALXIS.Platform.Metadata.Dataverse` | A protocol binding, a control binding, a connection profile of the command line |
| Solution operation | Import, upgrade, update, stage, patch, uninstall, export | | A model operation |
| Model operation | One edit to the model, such as adding an attribute, that the kernel performs and writes back | | |
| Diagnostic | A problem the kernel reports, with a code, a severity, the component instance and a position | `Diagnostic` | |
| Validation rule | A check the kernel runs. Its diagnostics have the prefix `TXM` | | A business rule, a lint rule |
| Data model | The entities, attributes and relationships of a system | | A database schema, an XML or JSON schema |

## Dataverse names

These follow Dataverse's SDK and Web API.

| Term | Meaning | In code | Dataverse's UI says |
|---|---|---|---|
| Entity | A kind of record, with its metadata | `EntityMetadata` | Table |
| Attribute | One property of an entity | `AttributeMetadata` | Column |
| Record | One instance of an entity, with its values | C# `Entity`, as in the SDK; TypeScript `IRecord` | Row |
| Option set | A set of options, global or local to one attribute | `OptionSetMetadata` | Choice |
| Relationship | A one-to-many or many-to-many link between two entities | `RelationshipMetadata` | |
| Intersect entity | The entity that holds the records of a many-to-many relationship | | |
| Alternate key | Attributes whose values identify a record | `EntityKeyMetadata` | Key |
| Field security | Which callers may read or change an attribute, by field security profile | `FieldSecurityProfile`, `FieldPermission` | Column security |

Table, column and row mean the storage of one database engine in the backend: database table, database column, database
row.

## Applications

| Term | Meaning | In code | Not to be confused with |
|---|---|---|---|
| Application | The metadata and the code in one repository, deployed to a runtime. In Dataverse terms, a set of solutions | | An app |
| App | A model-driven app: one `appmodule` with its sitemap | `AppModule` | An application |
| Custom application | An application that renders its own pages with code instead of an app | | |
| Application contract | What a caller may do in an application, in a form any channel can present | | |
| Channel | A way an application is used: a graphical front end, a conversation, an API, an agent | | A surface of a UI component |
| Runtime | What an application is deployed to and does not modify. The TALXIS runtime is the backend and the frontend together; Dataverse with its own UI is another. Nothing smaller is called a runtime | | The .NET runtime, a controller |
| Backend, frontend | The two halves of the TALXIS runtime, each a repository. Written as one word | | "back end", "front end", written as two words, mean any server side and any UI |
| Reference platform | Microsoft Dataverse with its model-driven apps, which the TALXIS runtime is compatible with | | |

## Behind the APIs

| Term | Meaning | In code | Not to be confused with |
|---|---|---|---|
| Data API | The Web API and the organization service over records. Forms, views and other component instances are read here as records of their entities, projected from the effective metadata | | The metadata API |
| Metadata API | The requests about entities, attributes, relationships and option sets, such as `EntityDefinitions` | | The data API |
| API package | A nupkg of the kernel with the shapes of one API: the metadata API, the solution messages or the application contract. No process, no transport | `…Protocols.…` | A protocol binding |
| Protocol binding | A nupkg of the backend that receives requests in one protocol and turns them into messages: the Web API, the organization service, an in-process call, the agent server | `…Binding` | An API package, a control binding |
| Message | One request in the backend's pipeline, with its name, parameters and caller | | |
| Pipeline stage | One step of a message: PreValidation, PreOperation, MainOperation, PostOperation, and the authorization between the first two | | |
| OData change set | The requests of a `$batch` that succeed or fail together | | A metadata delta |
| Entity provider | What answers for the records of one entity in the backend: the database, a projection from the effective metadata, computation, or a remote service | `…EntityProvider` | A data provider |
| Database table, column, row | The storage of one engine, provisioned from the data model | | An entity, an attribute, a record |
| Database schema | The database tables and indexes in one engine | | A data model |
| Environment snapshot | A saved state of one local environment: its solution state, its database and its files | | A metadata snapshot |

## User interface

| Term | Meaning | In code | Not to be confused with |
|---|---|---|---|
| UI component | A React component of the frontend | | A component instance |
| Control | A UI component that can be bound to an attribute or a dataset, and shipped so that a host can load it | | |
| Code component | A control built on the component framework of the reference platform (PCF). The code component contract is its lifecycle, manifest and context | | |
| Control binding | Where a form, a view or a page names a control and the attribute or dataset it shows: the `<control>` element of FormXml, for example | | A protocol binding |
| Parameter binding | One parameter of a control binding: a static value, or an attribute it is bound to | `IParameterBinding` | |
| Field control | A control for one attribute | | |
| Field | One attribute of one record in the frontend: its value, state and validation | `IField` | |
| Composite | A UI component made of others: a form, a grid, a gantt, a map | | |
| Composite definition | The data that configures a composite: its attributes, its layout, the names of the code it uses. It has a JSON schema. It is carried by a component instance of the reference platform such as a form, by the parameters of a control binding, or by a component instance of a declared component type | `I<Composite>Definition` | A type definition |
| Strict mode, free mode | The two ways a composite is used: strict takes a composite definition and switches, free exposes the UI components it is made of | | A tier |
| UI part | A named piece of a composite that a caller can replace | `parts` | A part of a component instance |
| Data provider | What reads and writes records for the frontend over one protocol or source | `…Provider` | An entity provider |
| Metadata provider | What reads metadata for the frontend | `IMetadataProvider` | |
| Form column, form row | A column or a row of a form's layout | | A database column, a record |
| Host | The page a UI component runs in, and the services it gives it: the first-party host, the TALXIS host, a local host | | A process host |
| Process host | A process that runs the kernel or the backend: the command line, the build, an editor, a server | | A host |
| Control page | A control shown as a whole page | | A custom page, which in Dataverse is a canvas page |
| Controller | The object that holds the state and the lifecycle of one control | `Controller`, `I<Composite>Controller`, `useController`, replacing `Runtime` | A runtime |
| Lint rule | A rule that runs on code using the frontend. Its diagnostics have the prefix `TXF` | | A validation rule |

## Code structure

| Term | Meaning | In code | Not to be confused with |
|---|---|---|---|
| Tier | A level of a repository's structure that may use the tiers below it and none above | | A solution layer |
| Solution zip | A packed solution, the file Dataverse imports | | A solution nupkg |
| Nupkg | A NuGet package, the `.nupkg` file | `NuPkg` | A solution zip, a PD package |
| Solution nupkg | A nupkg that carries one solution zip, built by the build SDK | | A solution zip |
| npm package | A package of the npm registry | `NpmPackage` | |
| PD package | A package for Dataverse's Package Deployer, with solution zips and data | `PdPackage` | A nupkg |
| Data package | The data files of Dataverse's Configuration Migration tool | `CmtPackage` | |
| Core package, format package, source package, API package, rules package, storage package, compatibility package | The nupkgs of the kernel and the backend, each named after what it holds | | |

## Words never used alone

Checked by the kernel's analyzer in the documents and in type names. A word is accepted only inside one of the phrases
or identifiers listed. Plurals and possessives count. A row with no identifiers holds for prose only.

| Word | Allowed only as | In code, allowed only as |
|---|---|---|
| component | component type, component instance, UI component, code component, React component, root component, component framework | |
| definition | type definition, composite definition, flow definition, entity definition, attribute definition | `ComponentTypeDefinition`, `CompositeDefinition`, `FlowDefinition`, `ElementDefinition`, `AttributeDefinition` |
| binding | protocol binding, control binding, parameter binding, step binding | `ProtocolBinding`, `ControlBinding`, `ParameterBinding`, `StepBinding` |
| layer | solution layer, scoped layer, personal layer, group layer, system layer, managed layer, unmanaged layer, active layer | `ComponentLayer`, `SolutionLayer`, `ScopedLayer`, `PersonalLayer`, `LayerStack` |
| snapshot | metadata snapshot, environment snapshot | `MetadataSnapshot`, `EnvironmentSnapshot` |
| change set | OData change set | |
| provider | data provider, metadata provider, entity provider, identity provider, storage provider | `DataProvider`, `MetadataProvider`, `EntityProvider`, `IdentityProvider`, `StorageProvider` |
| package | PD package, npm package, data package, core package, format package, source package, API package, rules package, storage package, compatibility package, generator package, Package Deployer, package manager | `PdPackage`, `CmtPackage`, `NpmPackage` |

## Words not used

| Word | Write instead | Except in |
|---|---|---|
| solution component | component instance | |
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
