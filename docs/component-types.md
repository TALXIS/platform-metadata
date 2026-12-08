# Component types and diagnostics

Status: **proposal**, for review. Nothing here is built yet, except the core `Diagnostic` (#159) and flows reporting
with it (#161).

The library will gain checks for every component type one rule at a time, and people outside this repo, such as the
build SDK and customers with their own SCF components, must be able to add rules of their own. This note records how
component types are modelled, how rules and their diagnostics are organised, and how others extend them, so each later
change follows the same shape. It builds on decisions already made elsewhere; "Related work" lists them.

## Terms

- **Component type**: a kind of solution component. Either a **platform type**, with a fixed Dataverse type code
  (Entity = 1, Workflow = 29, SystemForm = 60, ...), or an **SCF type**, a solution-aware table registered through the
  Solution Component Framework, whose type code is assigned per environment.
- **Component**: one instance of a type in a solution, such as one flow or one record of an SCF table.
- **Reader**: turns files into a component and reports what stops it from being read.
- **Rule**: checks a component that was read, and reports problems with it.
- **Diagnostic**: one problem, `TALXIS.Platform.Metadata.Diagnostic`: code, severity, message, optional location.
- **Extension**: an assembly outside this repo that adds rules, and typed SCF types for its own tables.

## Where component types come from

**Platform types are defined in code.** Dataverse fixes them, so this repo describes each with a row in
`ComponentDefinitionRegistry`. The registry stays data-driven, as `architecture.md` decided: serialization and layout
come from the row, with no processor class per type. A platform type gets a class only when we read its content into a
typed model, and that class only ties the row to the model and its rules.

**SCF types are declared by solution metadata, which is the source of truth.** A solution declares an SCF type with:

- the table, `Entities/<table>/Entity.xml` with `<IsSolutionAware>1</IsSolutionAware>`;
- its row in `Assets/solutioncomponentconfigurations.xml` (#157), which says how its records are laid out:
  `fileformat` (XML or JSON), `filescope` (one file per record or one per table), `isonetoonechildcomponent`;
- the records themselves, in that layout.

**Well-known SCF types are also modelled in code**, with a typed component class and a type class behind the same
interface as platform types, so callers, readers and rules use them interchangeably. Customers can model their own SCF
types the same way in an extension. The class says what the records mean; the metadata says whether the table exists
in the solution and how its records are laid out:

- the class is bound to its table by logical name, and takes its layout from the metadata, never from code;
- a class whose table no metadata declares is inactive for that workspace;
- when the class and the metadata disagree, for example a column the class reads is not on the table, the metadata wins
  and the type reports a diagnostic.

Any other SCF table is handled by `DynamicScfComponentType`, with its records as untyped `ScfRecord`s. Promoting a table
to a typed class later changes nothing for callers that work on the common interface.

The declaration is often in another solution than the records, and Microsoft's own SCF tables are declared in
Microsoft's managed solutions. SCF declarations are therefore resolved from the **effective metadata** that the
composition engine of #155 builds: the solution, its dependency closure and, where captured, an environment baseline.
Until that lands, they are resolved from every solution the workspace loads, and records whose table no loaded metadata
declares are skipped as today.

## Model

```csharp
// What the registry, packager, layering and diagnostics work with: every type, platform or SCF.
public abstract class SolutionComponentType
{
    public abstract string Name { get; }                      // stable key: "Workflow", or the table name for SCF
    public abstract ComponentDefinition Definition { get; }   // layout and identity
}

// The common typed interface: readers, rules and workspace queries are generic over TComponent.
public abstract class SolutionComponentType<TComponent> : SolutionComponentType where TComponent : MetadataBase { }

// Platform types: layout from the data-driven registry row.
public abstract class PlatformComponentType<TComponent> : SolutionComponentType<TComponent> where TComponent : MetadataBase { }
public sealed class WorkflowComponentType : PlatformComponentType<WorkflowMetadata> { }

// SCF types: bound to a table by name; layout from solutioncomponentconfiguration.
public abstract class ScfComponentType<TRecord> : SolutionComponentType<TRecord> where TRecord : ScfRecord
{
    protected ScfComponentType(string tableLogicalName) { }
    public ScfFileFormat FileFormat { get; }       // from the metadata, not from code
    public ScfFileScope FileScope { get; }
}

// A record of an SCF table, columns by name; typed records derive from it.
public class ScfRecord : MetadataBase { /* GetString, GetGuid, ... */ }

// A well-known SCF type in this repo.
public sealed class ConnectionReferenceComponentType : ScfComponentType<ConnectionReferenceMetadata>
{
    public ConnectionReferenceComponentType() : base("connectionreference") { }
}
public sealed class ConnectionReferenceMetadata : ScfRecord { public string? ConnectorId => GetString("connectorid"); }

// Any other SCF table the metadata declares.
public sealed class DynamicScfComponentType : ScfComponentType<ScfRecord>
{
    public DynamicScfComponentType(string tableLogicalName) : base(tableLogicalName) { }
}
```

```csharp
// Callers do not care which kind a type is.
IReadOnlyList<WorkflowMetadata> flows = workspace.GetComponents(SolutionComponentTypes.Workflow);
IReadOnlyList<ConnectionReferenceMetadata> references = workspace.GetComponents(SolutionComponentTypes.ConnectionReference);
public sealed class ConnectorMustBeKnown : ComponentRule<ConnectionReferenceMetadata> { /* ... */ }
```

- **Keyed by name.** SCF type codes differ between environments, and #56 needs types without codes (form tabs, BPF
  stages), so the registry is keyed by `Name`; the code is a fact about platform types only.
- **Registry per workspace.** It starts with the platform types and the well-known SCF types, binds the SCF ones to
  what the metadata declares, and adds a dynamic type for every other declared SCF table. The static
  `ComponentDefinitionRegistry` API stays, backed by the platform types: tools-cli calls `GetByName` / `GetByType`, and
  `Register` is public since #32.
- **Component identity** comes from #155's identity contract (`ISolutionComponent.Identity`), not a new type.
- **Generics over the typed model.** Readers and rules are `IComponentReader<TComponent>` and
  `ComponentRule<TComponent>`, whatever kind of type `TComponent` belongs to. SCF records are read generically from the
  layout the metadata gives, so a typed SCF type needs no reader of its own.
- **Singletons, not static abstract members.** Core targets `netstandard2.0` and `net462` and is loaded by the plug-in
  sandbox (#149, #159), so platform types are instances such as `SolutionComponentTypes.Workflow`, and nothing in core
  loads code.
- **Which SCF types are well known** is chosen by how often they appear in real solutions. A class never stands in for
  a declaration that no loaded metadata has.

## Layout

One folder and namespace per type modelled in code, platform or SCF, named after its type in the plural: the
`ComponentType` member for platform types, so `SystemForms/` and not `Forms/`, which `ComponentType.Form` (24) owns
(#55); the table for SCF types, so `ConnectionReferences/`. Child types and sub-parts (#56) live in their parent's
folder; the registry's `HasParent` / `RootComponent` decides. Types not modelled in code get no folder.

```
src/TALXIS.Platform.Metadata/
├── Diagnostic.cs, SourceLocation, MetadataBase, Label           shared by every type
├── ComponentType.cs, ComponentDefinition*.cs, SolutionComponentType*.cs
└── Components/
    ├── Entities/        EntityMetadata, AttributeMetadata, Attributes/, keys
    ├── Workflows/       WorkflowMetadata, FlowDefinitionMetadata, WorkflowComponentType, Rules/
    ├── SystemForms/  SavedQueries/  AppModules/  ...
    ├── ConnectionReferences/   ConnectionReferenceMetadata, ConnectionReferenceComponentType, Rules/   (well-known SCF)
    └── Scf/             ScfComponentType<T>, ScfRecord, DynamicScfComponentType
```

Every folder uses the same names: `<Type>Metadata` for a component, `<Part>Metadata` for a part of one,
`<Type>ComponentType` for the type, `Rules/` for its rules. `Validation` uses the same folder names for its per-type
rules. Moving `Components.Attributes` to `Components.Entities.Attributes` is a breaking change and is called out in its
PR.

## Diagnostics

- **One model.** Components report `Diagnostic`. A `ComponentDiagnostic` adds what every component problem has: the
  component type, the component's identity and, optionally, a path inside the file (JSON path or XPath). It replaces
  per-type wrappers such as `FlowDiagnostic`. The workspace keeps them in one list, so the validator and a language
  server (#64) read one place.
- **The code reaches every consumer.** A component diagnostic becomes a `ValidationResult` with its own code. Today flow
  results still carry `TXM000` (#161), so `NoWarn FLOW005` cannot work; that changes with the first step below.
- **Every rule has a descriptor**: code, title, default severity, optional help link. The registry rejects a descriptor
  whose code is not in its owner's prefix or range, and a prefix two owners claim.
- **A code keeps its meaning forever** (#47, `ValidationDiagnostics`). `docs/diagnostic-codes.shipped.txt` lists every
  released code and its default severity; a test fails when one disappears or changes. Numbers are taken when a PR
  merges, and renumbered in the PR if master moved ahead (#47).
- **Codes in use today**, which this design keeps: `TXM` (Validation, TXM000–TXM037), `TXQ` (queries, ranges in
  `query.md`), `TXR` (platform-runtime), `FLOW001`–`FLOW011` (flows). The build SDK's own `TXVAL001`/`TXVAL002`
  (#140) and `TALXISXSD001`, `TALXISGUID001`, `TALXISJSONSCHEMA001` (tools-devkit-build#23) are outside this repo.
- **How built-in component rules are numbered is the first open question.** Extensions always claim a prefix of their
  own, such as `CONTOSO`, and can report on any component type, including ours.

### Severity

Two mechanisms exist and stay: the build SDK logs each result under its code, so `NoWarn`, `WarningsAsErrors` and
`MSBuildWarningsAsErrors` work per code (tools-devkit-build#113, #130); and options on the validator set the severity
of specific findings (`IncompleteMetadataSeverity`, #131). `DiagnosticSeverity` has only Error and Warning (#159). A
host-independent override, such as `.editorconfig`, is the third open question.

## Extensions

An extension is a class library that references `TALXIS.Platform.Metadata` (`netstandard2.0`). It adds rules, and
typed SCF types for its own tables, built exactly like the well-known ones in this repo. It cannot add platform types,
and the solution metadata still decides whether its tables exist and how their records are laid out.

```csharp
[assembly: ComponentExtension(typeof(ContosoExtension))]

public sealed class ContosoExtension : IComponentExtension
{
    public void Register(ComponentExtensionBuilder builder) => builder
        .ClaimPrefix("CONTOSO")
        .AddComponentType(new WidgetComponentType())
        .AddRule(new WidgetEndpointMustBeHttps())
        .AddRule(new FlowMustHaveDescription());   // a rule on a platform type
}

// The table is declared by the customer's own solution, like any SCF table.
public sealed class WidgetComponentType : ScfComponentType<Widget>
{
    public WidgetComponentType() : base("contoso_widget") { }
}

public sealed class Widget : ScfRecord
{
    public string? Endpoint => GetString("contoso_endpoint");
}

public sealed class WidgetEndpointMustBeHttps : ComponentRule<Widget>
{
    public override DiagnosticDescriptor Descriptor { get; } =
        new("CONTOSO001", "Widget endpoint must use HTTPS", DiagnosticSeverity.Error);

    public override void Check(Widget widget, ComponentRuleContext context)
    {
        if (widget.Endpoint is { } url && !url.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            context.Report(widget, $"Widget '{widget.Name}' uses '{url}'.", path: "contoso_endpoint");
    }
}
```

- **Registration is explicit.** The assembly attribute only finds the entry point; nothing is found by scanning types.
- **This repo's rules are an extension too**, always loaded, so the public contract is enough for every rule we ship.
- **`ComponentRuleContext`** gives read-only access to the workspace, so a rule can look at other components.
- **Readers stay in this repo.** Records of any SCF table are read generically from the layout the metadata gives.
- **The contract stays small.** Only what extensions need is public in core (#131: public API is API we have to keep).

### Loading

Each host finds extensions its own way:

- **Build SDK**: an MSBuild item `DataverseComponentExtension`, filled by a project reference
  (`<ProjectReference ... DataverseComponentExtension="true" ReferenceOutputAssembly="false" />`) or by a NuGet
  package's `build/.props`, and passed to `ValidateSolution`. Extension codes then work with `NoWarn` and
  `WarningsAsErrors` like ours (tools-devkit-build#113, #124).
- **txc and a language server**: an option or the same items read from the project (tools-cli#99 asks for a related
  hook for per-type commands).

Loading code lives in a separate package, `TALXIS.Platform.Metadata.Extensions`, targeting modern .NET, never in core:
`AssemblyLoadContext` is not in `netstandard2.0`, and core must stay safe for the plug-in sandbox. The loader gives each
extension its own load context and shares `TALXIS.Platform.Metadata*` from the host, so types match. A reused MSBuild
node must neither lock the customer's DLL nor load a second assembly with the same identity, which throws
`FileLoadException` (tools-devkit-build#112). An extension built against an incompatible contract is refused with a
diagnostic, not a `MissingMethodException`.

A `TALXIS.Platform.Metadata.Testing` package lets an extension test one rule against a record and check its codes.

## What enforces this

- `Microsoft.CodeAnalysis.PublicApiAnalyzers` on core, `Serialization.Xml` and `Validation`, as already on `Query`: the
  extension contract is public API, and a break must show in the diff.
- IDE0130 (namespace matches folder) in core only. `Serialization.Xml` deliberately keeps template folders in one
  namespace (#94), so the rule is not turned on there.
- The registry's checks on prefixes, ranges and descriptors, which also run for extensions when they load.
- Tests: every platform type we read has its folder and descriptors; the shipped codes file matches.

No custom analyzer is planned. Codes and prefixes are data that extensions register at run time, where an analyzer
cannot see them.

## Related work

- **#155, metamodel layering** (unmerged branch `users/alexander.zekelin/metamodel-layering`): an instance-based reader,
  the identity contract, and composition across solutions with "nested-component composition and declared capability
  coverage" in the registry. This design reuses its identity contract and its effective metadata for SCF definitions,
  so its identity and composition slices should land before step 3.
- **Branch `claude/peaceful-curie-7d6m9b`** (no PR): form, view and sitemap rules numbered TXM027–TXM037, which master
  has since used. They are the first rules this design would number, so they should wait for the first open question.
- **#56** (sub-part types without codes), **#49** and **#46** (the CLI reads behaviour from the model): covered by a
  registry keyed by name; they can be closed against the PRs that implement it.
- **#64** (language server): diagnostics carry a start position only; ranges come with it (#159).
- **#139**: consolidating known false positives across three repos; the registry is a natural home for that list.

## Plan

Each step is its own PR.

1. Analyzers: `PublicApiAnalyzers` on the three packages and IDE0130 in core. No behaviour change.
2. Flow results carry their FLOW code in `ValidationResult.Code`.
3. `SolutionComponentType`, the registry per workspace, `ComponentDiagnostic`, descriptors, the shipped codes file;
   flows move onto them. After #155's identity contract.
4. Folders and namespaces as in "Layout". Renames only; `Components.Attributes` moves.
5. SCF types from solution metadata, `ScfComponentType<T>`, `DynamicScfComponentType`, the first well-known SCF type,
   and validation asking the registry which type owns a file instead of `WorkspaceFiles.IsComponentDataFile` guessing
   from paths.
6. `TALXIS.Platform.Metadata.Extensions` (contract in core, loader outside), the testing package, then
   `ValidateSolution` in tools-devkit-build (separate PR there).

## Open questions

1. **Codes of built-in component rules.** Should a code show its component type?
   - *A prefix per component type* (`FLOW`, `FORM`, `VIEW`, ...). Readable at a glance, and FLOW already works this way.
     But #47 replaced per-validator prefixes with one `TXM` family, and tens of types means tens of prefixes.
   - *One `TX` family with a range per component type*, as `TXQ` has ranges per area in `query.md`. Consistent with
     #47; the type shows in the range table and on the diagnostic, not in the letters.
   - FLOW001–FLOW011 keep their codes either way.
2. **SCF declarations nobody loaded.** Until #155's effective metadata exists, records of a table no loaded solution
   declares are skipped, even for a well-known type. Should a referenced solution package, or an environment's
   `solutioncomponentdefinitions`, be a source before then?
3. **A host-independent severity override**, such as `talxis_diagnostic.<code>.severity` in `.editorconfig`, for txc
   and a language server, next to the MSBuild properties and validator options that exist. It would need a mapping for
   Roslyn's `none` and `suggestion`.
4. **A tier without code.** Is an XSD or JSON Schema per SCF table, declared in the solution project, enough of one?
   Rules declared in configuration are not proposed.
5. **Scope of extensions**: rules and typed SCF types only, or also custom readers and writers for SCF tables whose
   files are not standard records, and the per-type commands tools-cli#99 asks for.
