# Architecture

## Overview

TALXIS Platform Metadata is a typed C# object model for model-driven platform components. It serves as the shared kernel for all tools and services that need to understand, validate, or manipulate platform metadata, whether from files on disk, a live environment API, or an in-memory workspace.

The long-term vision is to build a lightweight, embeddable metadata runtime that replicates Dataverse solution framework behavior (layering, merging, dependency resolution) and can serve metadata via APIs, run in WASM, and power a language server. See [Runtime Architecture](runtime-architecture.md) for the full design.

## Design Philosophy: Simplify, Don't Replicate

Microsoft's SolutionPackager has 35+ dedicated processor classes built up over 15 years. We don't replicate that complexity. Instead:

- **~80% of components are structurally identical** - an XML element extracted from customizations.xml, written to a folder with a naming pattern. The differences are configuration, not behavior.
- **Only ~5 components have special serialization** - Entity (subfolders for forms/views), AppModule (navigation subfolder), PluginAssembly/WebResource (binary + .data.xml), Template (sub-elements as files). Everything else is "extract element → write file."
- **SCF and GenericComponent already prove the simplified model works** - one handler with dynamic config, not a class per type.

So instead of a processor-per-type hierarchy, the model has one abstraction for every component type: a
`SolutionComponentType` with a name, how its components are keyed and, for a child type, its parent. The workspace
holds components by type, so validators, writers and summaries need no code per type. A format package, such as
`Serialization.Xml` for SolutionPackager folders, knows how each type is laid out, and only the few special cases get
code of their own. See [Component types](component-types.md).

## Two Component Architectures

The platform has two distinct component systems (see [blog post](https://blog.networg.com/dataverse-solution-component-types/)):

### Platform Components (type codes 1–660+)
- Fixed, well-known type codes (1=Entity, 2=Attribute, 60=Form, 91=PluginAssembly, etc.)
- Definitions live in `customizations.xml`
- Static XML schemas (XSD-validatable)
- SolutionPackager splits them into per-component files
- Readable diffs in source control

### SCF Components (Solution Component Framework)
- SCF is not a single type code. It is the extensibility framework for dynamically registered components
- Hardcoded types (<1000) have dedicated processors: CustomControl/PCF (66), CanvasApp (300), EnvironmentVariable (380), Bot (403)
- Dynamic types (>=10000) are registered at runtime via `SolutionComponentDefinition` entity (type 270)
- Type codes can differ between environments. Identity is by `ComponentName` + `SchemaName`, not type code
- No static schema; each component owner decides format (JSON or XML)
- Single `ScfPacker` handles all SCF child components for source control integration
- Less readable in source control (GUIDs, encoded properties)
- SmartDiff is built into the framework and applies automatically to all SCF types

Both are first-class in our model. Platform types are built in (`SolutionComponentTypes`); SCF types are to be registered in the workspace's registry from the solution metadata that declares them ([Component types](component-types.md)).

### Schema validation of solution component instances

Records of solution-aware tables and SCF components are exported in the layout their table's `filescope` sets: one file per record (Individual), `<entity set>/<key>/<logical name>.xml`, or one file per table (Global), `Assets/<entity set>.xml`. Child components nest the same shape inside their parent's folder. The root element and children are the table and its columns, so their schema is the table definition, which an embedded XSD cannot express, and `SolutionValidator` skips them. Any other XML file whose root no XSD declares gets a `TXM037` warning instead of a schema error, so a new Microsoft component type does not fail validation. `Assets/solutioncomponentconfigurations.xml` is validated by `SolutionComponentConfiguration.xsd`.

Not covered yet:
- **Record contents.** Records are not checked against their table definition. The definition and its configuration usually ship in a separate solution from the records: the records' solution then has no root components and no `Assets` folder.
- **JSON and YAML records.** Tables configured with `fileformat` 1 export `.json` records, which `JsonValidator` leaves alone, and the source-control sync can write `.yml`.
- **Layouts behind feature flags.** One-to-one child components are written into their parent's folder without a key folder, and a Global child table as `<parent folder>/<entity set>.xml`. These files get `TXM037`.
- **Column payload files.** Memo and file columns can be exported as separate files next to the record (`<key>/<column><extension>`, `<key>/<column>/<file name>`); one with an `.xml` extension is schema-checked like any other XML file.
- **N:N associations between records.** Exports place intersect rows as `<{relationship}set>` elements in `Other/Customizations.xml`, which `Solution.xsd` does not allow.

## Solution Layering

The platform uses a layering system for component state:

```
Active (unmanaged)          ← maker customizations, one shared layer
Managed Solution N          ← installed in order
Managed Solution 2
Managed Solution 1
System                      ← Microsoft out-of-box
```

**Resolution rules:**
- **Most components: top wins** - the highest layer's value is the active state
- **Forms, sitemaps, model-driven apps: merge** - layers are combined, not replaced
- **Managed properties** control what downstream layers can customize

Our model represents layers explicitly. `SolutionLayerManager` keeps a stack of layers per component, keyed by the
component's type name and key (`ComponentIdentity`). A stack resolves top-wins, unless a merger is registered for its
type (forms, site maps, apps and ribbons), in which case its layers are merged.

## Components as Objects

Each component is a C# object, not a raw XML node. The object enforces constraints and tracks state:

```csharp
var workspace = new XmlWorkspaceReader().Load("src/Solutions.DataModel");

var entity = workspace.Find(SolutionComponentTypes.Entity, "udpp_warehouse");
entity!.AddAttribute(new StringAttributeMetadata { LogicalName = "udpp_name", MaxLength = 200 });

new XmlWorkspaceWriter().Write(workspace, "src/Solutions.DataModel"); // untouched files stay byte-for-byte the same
```

### Roundtrip-safe serialization

The model preserves XML elements and attributes it doesn't understand:
- `Load → Save` with no changes = zero git diff
- Unknown children are preserved (forward compatibility)
- Only modified files are written (dirty tracking)

Implementation: model classes wrap the original `XElement`. Known properties read/write through it. Unknown nodes pass through untouched.

## Workspace Context (planned)

The core model doesn't touch the filesystem; the format packages read and write files today. A planned `IWorkspaceContext` would carry their I/O:

| Implementation | Use case |
|---|---|
| `FileSystemContext` | Standalone scripts, `dotnet new`, direct disk |
| `TransactionalContext` | CLI - buffered writes, rollback on failure |
| `InMemoryContext` | Language server, tests - no disk |
| `ApiContext` | Live environment metadata (future) |

## Packages

| Package | Holds |
|---|---|
| `TALXIS.Platform.Metadata` | Component types, the workspace, component models (`Components`), solutions and layering (`Solutions`), merging, diagnostics |
| `TALXIS.Platform.Metadata.Dataverse` | Dataverse facts: type codes, aliases and flags (`DataverseComponentTypes`), system columns |
| `TALXIS.Platform.Metadata.Serialization.Xml` | The SolutionPackager folder format: `XmlWorkspaceReader`, `XmlWorkspaceWriter`, export normalization |
| `TALXIS.Platform.Metadata.Validation` | XSD schemas and the solution, workspace, relationship, view, GUID and CMT validators |
| `TALXIS.Platform.Metadata.DataMigration` | Configuration Migration packages: model, reader, writer, schema building |
| `TALXIS.Platform.Metadata.Query` | FetchXML parsing and validation |
| `TALXIS.Platform.Metadata.Packaging` | Running SolutionPackager |

## Target Framework

`netstandard2.0` - maximum compatibility (the core model and `TALXIS.Platform.Metadata.Query` also target `net462` for the Dataverse plug-in sandbox):
- MSBuild tasks (build SDK)
- Template post-action scripts (.NET 10 file-based apps)
- CLI, language server (.NET 10)
- Runtime services (future)

Zero external dependencies beyond `System.Xml.Linq` and `System.Text.Json`.
