# Gaps

This document lists what the design asks for and the code does not do, by milestone of the [roadmap](roadmap.md).

This document and [conformance.md](conformance.md) say where the code stands against the design. The design documents
carry no status, and the usage and nupkg pages document the public API of the nupkgs as it is. Behavior of Dataverse is
in the conformance table, one behavior to a row; a row here points to that row and does not repeat it.

## Rules

- DO remove a row in the pull request that closes its gap. This document gets shorter
- DO add a row when the design gains something the code lacks, in the pull request that changes the design
- DO say what the code does, with the C# type or member that does it. A row that only says "missing" names nothing to
  change
- DO NOT write here who works on a gap or when. That is in the issue tracker; an issue names the row
- DO refer to a row by its id, such as G101. An id is not reused

## 1. Metadata without files

| Id | Design | Code |
|---|---|---|
| G101 | A component type is identified by name. The registry of component types belongs to the workspace | A component type is identified by a Dataverse component type code. `ComponentDefinitionRegistry` is static; the reader and the writer do not consult it |
| G102 | The workspace is in core and holds no path | `Workspace` is in `TALXIS.Platform.Metadata.Serialization.Xml` and holds the original documents and a root path |
| G103 | Readers and writers work on file sets, one of them in memory | One way in: `XmlWorkspaceReader.Load(path)`, from disk |
| G104 | A component instance is written from the metadata alone | The writer needs the original documents. It does not write a form, view, workflow, app module or sitemap created in memory, and it drops an attribute added to a loaded entity |
| G105 | Only what changed is written | Every file is written on save |
| G106 | The body of a form, sitemap, app module or ribbon is a tree of component elements with identities | An untyped tree of nodes. No identity and no address for a component element |
| G107 | Public C# type names follow the glossary: `ComponentTypeDefinition` and its registry, `ComponentTypeCode` in the Dataverse runtime profile, `ComponentContribution`, `MetadataDelta`, `Diagnostic` for every result of a check | `ComponentDefinition`, `ComponentDefinitionRegistry`, `ComponentSourceSnapshot` and `LayerComponentDescriptor` are in `eng/GlossaryBaseline.txt`. The enum `ComponentType` holds component type codes. Checks return `ValidationResult`, `FlowDiagnostic` and `CmtFindings` beside `Diagnostic`. The component instance id is `ComponentIdentity.ObjectId`, not `ComponentId`. `DataverseSystemColumns` and `CmtSystemTables` use the UI's names for system attributes and system entities |

## 2. Whole-workload workspace

| Id | Design | Code |
|---|---|---|
| G201 | The dependency closure comes from references to projects and solution nupkgs | `LoadMany` takes folders and an order chosen by the caller |
| G202 | The solution zip is a format | `Packaging` runs the SolutionPackager tool. No reader of its own |
| G203 | Dataverse's own solutions come in as reference solution nupkgs | Hard-coded lists of system entities and attributes |
| G204 | A live environment is a metadata source | None |
| G205 | A consumer that asks what the workload amounts to reads one effective metadata. An export still writes what the named solution owns | No shared effective metadata. Validation combines the copies of an entity in the internal `WorkspaceEntityMetadataProvider`, the component instance lists keep the copy loaded last, and `SolutionLayerManager.Resolve` has no caller |
| G206 | Effective metadata is read-only, versioned, explains where a value comes from and says what it covers | None of the four |
| G207 | References between component instances form a graph, and a validation rule reports what does not resolve | The kernel extracts no reference. A control binding to an attribute that does not exist passes validation |
| G208 | The kernel reads a configured component type from its component type definition and checks its component instances against it | Files of component instances of such component types pass validation, and the writer writes them back as text |
| G209 | Solution layers, resolution and merge as Dataverse has them | [conformance](conformance.md): solution layers, resolution by component type, form and sitemap differences |
| G210 | Dataverse's behavior is established by fixtures recorded from an environment | No conformance row names a fixture |

## 3. Feedback on edit

| Id | Design | Code |
|---|---|---|
| G301 | A change produces a metadata version and a metadata delta, and the kernel recomputes only what the change affects | Mutable metadata, full reload, linear lookups, no change tracking |
| G302 | Any two states can be compared, and the difference delivered to an environment | None |
| G303 | API package for language features | None |
| G304 | Workspace edits are described as data and return text edits | None |
| G305 | From a change to its diagnostics within the budget | Validation compiles the set of XML schemas on every call and opens each file several times |

## 4. Offline loop

| Id | Design | Code |
|---|---|---|
| G401 | Workspace edits for the component instances a workload consists of | `Add*` and `Remove*` on the workspace and a few helpers. No workspace edit for forms, views, app modules, sitemaps, security roles or plug-in steps |
| G402 | C# and TypeScript types generated from the effective metadata | None |
| G403 | Metadata API package | None. The entity, attribute and relationship C# classes have no `MetadataId`, no `ObjectTypeCode`, no alternate keys and no managed properties |
| G404 | Solution messages: import and uninstall of a solution zip | None |
| G405 | The data API serves what a front end reads as records of their entities, projected from the effective metadata: the app module with its sitemap, forms, saved queries, control manifests, commands | None. `layoutjson`, which Dataverse's UI reads, is not produced from `layoutxml` |

## 5. Solution lifecycle

| Id | Design | Code |
|---|---|---|
| G501 | Managed properties, install, update, upgrade, patch, uninstall | [conformance](conformance.md): managed properties, solution operations, dependencies |
| G502 | The difference between two solution versions of the same solution | None |
| G503 | The full set of solution messages with Dataverse's results and refusals, and export | None |
| G504 | A PD package as a sequence of messages | The data package of a deployment is read, checked and built ([data migration](data-migration.md)). Nothing represents the sequence |

## 6. Metadata as a service

| Id | Design | Code |
|---|---|---|
| G601 | A change feed that a data service and a program that caches metadata rely on | None |
| G602 | Metadata snapshots for fast start | None |
| G603 | The browser build answers the metadata API | Core and `TALXIS.Platform.Metadata.Serialization.Xml` run in a browser. The reader takes only a path |

## 7. Workload contract

| Id | Design | Code |
|---|---|---|
| G701 | Declarative business rules with one meaning for every caller | Nothing represents them |
| G702 | Behavior told apart from presentation in forms, views and commands | Nothing represents it |
| G703 | API package for the workload contract | None |

## 8. Deployed metadata and user layers

| Id | Design | Code |
|---|---|---|
| G801 | User layers above the solution layers, each owned by a user or a team, rather than a fixed set | `SolutionLayerKind` is an enumeration of four kinds |
| G802 | What a user layer may change is declared in deployed metadata | None |

## 9. Additional formats and runtimes

| Id | Design | Code |
|---|---|---|
| G901 | A second format and a runtime profile for a second runtime are added without a change to core | Blocked by G101 to G104 |

## SolutionPackager format

Defects in reading and writing that belong to no milestone.

| Id | Design | Code |
|---|---|---|
| G011 | The date and time behavior of an attribute is read as exported solutions number it: 1 user local, 2 date only, 3 time zone independent (observed) | The reader takes 1 as date only, 2 as time zone independent and 3 as user local. The writer mirrors it |
| G012 | The reader reads the flags of a view | `IsQuickFindQuery` and `IsPrivate` are C# properties of the view class. Nothing sets them |
| G013 | A lookup attribute knows its target entities | `Targets` is a C# property of the lookup attribute class and the reader does not set it. A resolver from relationships exists inside `TALXIS.Platform.Metadata.DataMigration` only |
| G014 | An unchanged solution is written back byte for byte | The writer rebuilds the root components of the manifest: it adds an omitted `behavior` XML attribute and drops XML attributes that no C# property holds. A file in another encoding is written as UTF-8 |

## Code rules

| Id | Design | Code |
|---|---|---|
| G001 | The build checks tiers, banned dependencies and duplication ([code rules](code-rules.md)) | `TALXIS.Platform.Metadata.Query` has a banned symbol list. No tier check, no duplication check, no architecture test |
| G002 | The public API is recorded and a change to it is visible in review | Recorded for `TALXIS.Platform.Metadata.Query` only |
